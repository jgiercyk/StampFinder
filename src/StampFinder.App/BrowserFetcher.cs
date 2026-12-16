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
                Status = cleared || result.HttpStatusCode == 0 ? 200 : result.HttpStatusCode,
                Html = html,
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

    public void Dispose()
    {
        _form.AllowClose = true;
        _form.Close();
        _form.Dispose();
        _gate.Dispose();
    }
}
