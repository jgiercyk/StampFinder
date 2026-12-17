using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using StampFinder.Core;

namespace StampFinder.App;

/// <summary>
/// Loads pages in the built-in browser (WebView2) so scripts run and the site sees a real browser.
/// Thread ownership: the browser window and every WebView2 call belong to the UI thread.
/// <see cref="GetAsync"/> may be called from any thread; it posts the work to the UI thread and
/// a gate makes page loads strictly one at a time.
/// </summary>
public sealed class BrowserFetcher : IPageFetcher, IDisposable
{
    private const string ReadPageScript = "document.documentElement.outerHTML";
    private const int ChallengePollMs = 1000;
    private const int HttpOk = 200;

    // Limits on the walk through a page's own data, so a huge or cyclic page cannot stall the browser.
    private const int PageDataMaxNodes = 300000;
    private const int PageDataMaxDepth = 14;
    private const int PageDataMaxListings = 1000;

    // Sites built on Nuxt or Next keep the data behind their result cards in a page variable (the
    // names are in settings). This walks it for objects that have a "url" and returns [{url, seller, condition, format, listed}] for the fields
    // whose names match the hints (exactly, or ending in "_" + hint), also looking in "details".
    private const string PageDataScript = @"(function (hints, limits, roots) {
  try {
    var out = [], seen = new Set(), budget = limits.nodes;
    function pick(o, keys) {
      for (var i = 0; i < keys.length; i++) {
        var hint = keys[i].toLowerCase();
        for (var k in o) {
          var v = o[k];
          if (typeof v === 'number' && isFinite(v) && v > 0) v = String(v);
          if (typeof v !== 'string' || !v) continue;
          var name = k.toLowerCase();
          if (name === hint || name.endsWith('_' + hint)) return v;
        }
      }
      return '';
    }
    // A listing time given as seconds or milliseconds since 1970 becomes an ISO date; text is passed on as it is.
    function when(v) {
      if (!/^\d{9,13}$/.test(v)) return v;
      var n = Number(v);
      return new Date(n < 1e11 ? n * 1000 : n).toISOString();
    }
    function field(o, keys) {
      return pick(o, keys) || (o.details && typeof o.details === 'object' ? pick(o.details, keys) : '');
    }
    // A listing's photo: a field holding a web address, or a list of them (the first is the main photo).
    function photo(o, keys) {
      for (var i = 0; i < keys.length; i++) {
        var v = o[keys[i]];
        if (Array.isArray(v)) v = v[0];
        if (typeof v === 'string' && /^https?:\/\//i.test(v)) return v;
      }
      return '';
    }
    function walk(n, depth) {
      if (!n || typeof n !== 'object' || depth > limits.depth || seen.has(n) || budget-- <= 0) return;
      seen.add(n);
      if (Array.isArray(n)) { for (var i = 0; i < n.length; i++) walk(n[i], depth + 1); return; }
      if (typeof n.url === 'string' && n.url && out.length < limits.listings) {
        var s = field(n, hints.seller), c = field(n, hints.condition), f = field(n, hints.format), d = when(field(n, hints.listed)), p = photo(n, hints.image);
        if (s || c || f || d || p) out.push({ url: n.url, seller: s, condition: c, format: f, listed: d, image: p });
      }
      // A property that throws when read (a getter on a framework object) is skipped; the rest is still walked.
      for (var k in n) { try { walk(n[k], depth + 1); } catch (e) { } }
    }
    roots.forEach(function (name) { walk(window[name], 0); });
    return out;
  } catch (e) { return []; }   // no readable data: the listings are still classified from their titles
})";

    private readonly SynchronizationContext _ui;
    private readonly AppSettings _settings;
    private readonly string _userDataFolder;
    private readonly BrowserForm _form;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Task? _initialization;
    private Task<CoreWebView2Environment>? _environment;

    /// <summary>Must be constructed on the UI thread.</summary>
    public BrowserFetcher(AppSettings settings, string userDataFolder)
    {
        _ui = SynchronizationContext.Current
            ?? throw new InvalidOperationException("BrowserFetcher must be created on the UI thread.");
        _settings = settings;
        _userDataFolder = userDataFolder;
        _form = new BrowserForm();
    }

    /// <summary>Shows the browser window so the user can pass a site's check or sign in. UI thread only.</summary>
    public async Task ShowWindowAsync(IWin32Window owner)
    {
        await EnsureReadyAsync();
        if (!_form.Visible) _form.Show(owner);
        _form.Activate();
    }

    public Task<FetchResult> GetAsync(Uri uri, CancellationToken ct)
    {
        var completion = new TaskCompletionSource<FetchResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        _ui.Post(async _ =>
        {
            try
            {
                completion.TrySetResult(await LoadAsync(uri, ct));
            }
            catch (OperationCanceledException)
            {
                completion.TrySetCanceled(ct);
            }
            catch (Exception ex)
            {
                // Boundary catch: whatever WebView2 throws (runtime missing, browser process gone)
                // becomes a failed fetch the caller reports, never a crashed search.
                completion.TrySetResult(new FetchResult { FinalUri = uri, Error = "Built-in browser error: " + ex.Message });
            }
        }, null);
        return completion.Task;
    }

    private Task EnsureReadyAsync() => _initialization ??= InitializeAsync();

    /// <summary>The shared browser environment (one profile folder) for other windows that show web pages. UI thread only.</summary>
    public async Task<CoreWebView2Environment> EnvironmentAsync()
    {
        try
        {
            Directory.CreateDirectory(_userDataFolder);
            return await (_environment ??= CoreWebView2Environment.CreateAsync(null, _userDataFolder));
        }
        catch
        {
            _environment = null; // let a later request try again, e.g. after the runtime is installed
            throw;
        }
    }

    private async Task InitializeAsync()
    {
        try
        {
            var environment = await EnvironmentAsync();
            _ = _form.WebView.Handle; // the control needs a window handle before the browser can attach to it
            await _form.WebView.EnsureCoreWebView2Async(environment);
        }
        catch
        {
            _initialization = null; // let the next request try again, e.g. after the runtime is installed
            throw;
        }
    }

    private async Task<FetchResult> LoadAsync(Uri uri, CancellationToken ct)
    {
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return new FetchResult { FinalUri = uri, Error = $"Unsupported address scheme '{uri.Scheme}'." };

        await _gate.WaitAsync(ct);
        try
        {
            await EnsureReadyAsync();
            var core = _form.WebView.CoreWebView2;

            var navigated = new TaskCompletionSource<CoreWebView2NavigationCompletedEventArgs>();
            void OnCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e) => navigated.TrySetResult(e);

            CoreWebView2NavigationCompletedEventArgs result;
            core.NavigationCompleted += OnCompleted;
            try
            {
                core.Navigate(uri.AbsoluteUri);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(_settings.RequestTimeoutSeconds));
                using (timeout.Token.Register(() => navigated.TrySetCanceled()))
                {
                    result = await navigated.Task;
                }
            }
            catch (OperationCanceledException)
            {
                core.Stop();
                ct.ThrowIfCancellationRequested();
                return new FetchResult { FinalUri = uri, Error = "Timed out." };
            }
            finally
            {
                core.NavigationCompleted -= OnCompleted;
            }

            if (!result.IsSuccess && result.HttpStatusCode == 0)
                return new FetchResult { FinalUri = uri, Error = $"The built-in browser could not load the page ({result.WebErrorStatus})." };

            await Task.Delay(_settings.BrowserSettleMs, ct);
            var html = await ReadPageAsync();

            // Many bot checks clear by themselves after a few seconds in a real browser.
            var waited = false;
            var deadline = DateTime.UtcNow.AddSeconds(_settings.BrowserChallengeWaitSeconds);
            while (ListingExtractor.LooksLikeChallengePage(html) && DateTime.UtcNow < deadline)
            {
                waited = true;
                await Task.Delay(ChallengePollMs, ct);
                html = await ReadPageAsync();
            }
            var cleared = waited && !ListingExtractor.LooksLikeChallengePage(html);

            return new FetchResult
            {
                FinalUri = Uri.TryCreate(core.Source, UriKind.Absolute, out var final) ? final : uri,
                // The status belongs to the first response; once a check has cleared, the page now shown is the real one.
                Status = cleared || result.HttpStatusCode == 0 ? HttpOk : result.HttpStatusCode,
                Html = html + await ReadPageDataAsync(),
            };
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<string> ReadPageAsync()
    {
        var json = await _form.WebView.ExecuteScriptAsync(ReadPageScript);
        return JsonSerializer.Deserialize<string>(json) ?? "";
    }

    /// <summary>
    /// The page's own listing data as a block the extractor understands, or "" when the page has none.
    /// "&lt;" is written as an escape so nothing in the data can close the block early.
    /// </summary>
    private async Task<string> ReadPageDataAsync()
    {
        var hints = JsonSerializer.Serialize(new
        {
            seller = _settings.PageDataSellerKeys ?? new List<string>(),
            condition = _settings.PageDataConditionKeys ?? new List<string>(),
            format = _settings.PageDataFormatKeys ?? new List<string>(),
            listed = _settings.PageDataListedKeys ?? new List<string>(),
            image = _settings.PageDataImageKeys ?? new List<string>(),
        });
        var limits = JsonSerializer.Serialize(new { nodes = PageDataMaxNodes, depth = PageDataMaxDepth, listings = PageDataMaxListings });
        var roots = JsonSerializer.Serialize(_settings.PageDataRoots ?? new List<string>());
        var json = await _form.WebView.ExecuteScriptAsync($"{PageDataScript}({hints}, {limits}, {roots})");
        if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith('[') || json.Trim() == "[]") return "";
        return $"<script type=\"application/json\" id=\"{ListingExtractor.PageDataElementId}\">{json.Replace("<", "\\u003c")}</script>";
    }

    public void Dispose()
    {
        _form.AllowClose = true;
        _form.Close();
        _form.Dispose();
        _gate.Dispose();
    }
}
