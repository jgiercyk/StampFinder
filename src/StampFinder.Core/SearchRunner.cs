using System.Text.RegularExpressions;

namespace StampFinder.Core;

public sealed record SearchProgress(int Done, int Total, string Message);

/// <summary>What a run may leave out and whom it tells as it goes.</summary>
public sealed class SearchRunOptions
{
    /// <summary>Website name and wanted key; true when that search was done recently enough to leave alone.</summary>
    public Func<string, string, bool>? IsFresh { get; init; }

    /// <summary>Called once for every finished search, possibly from several threads at once.</summary>
    public Action<PairOutcome>? OnOutcome { get; init; }
}

/// <summary>Searches every enabled site for every wanted stamp.</summary>
public sealed class SearchRunner
{
    private const int TooManyRequests = 429;

    private readonly SiteAccess _access;
    private readonly AppSettings _settings;

    public SearchRunner(SiteAccess access, AppSettings settings)
    {
        _access = access;
        _settings = settings;
    }

    public SearchRunner(IPageFetcher fetcher, AppSettings settings) : this(new SiteAccess(fetcher, fetcher), settings)
    {
    }

    /// <summary>
    /// The websites are searched side by side. A website read as pages is asked one page at a
    /// time with a pause between; a search service (the eBay API) takes several searches at once.
    /// Outcomes come back in website order, then wanted-list order. A cancelled run throws, and
    /// what it had finished by then has already gone to <see cref="SearchRunOptions.OnOutcome"/>.
    /// </summary>
    public async Task<List<PairOutcome>> RunAsync(
        IReadOnlyList<SiteConfig> sites, IReadOnlyList<WantedStamp> wanted,
        IProgress<SearchProgress>? progress, CancellationToken ct, SearchRunOptions? options = null)
    {
        var active = sites.Where(s => s.Enabled && s.IsSearchable).ToList();
        wanted = wanted.Where(w => w.Include).ToList();
        var work = active
            .Select(site => (Site: site, Stamps: wanted.Where(w => options?.IsFresh?.Invoke(site.Name, w.Key) != true).ToList()))
            .ToList();
        var run = new RunState(work.Sum(w => w.Stamps.Count), progress, options?.OnOutcome);

        // Task.Run: a site whose fetcher answers without ever yielding must not hold up the others.
        var perSite = await Task.WhenAll(work.Select(w => Task.Run(() => RunSiteAsync(w.Site, w.Stamps, run, ct), ct))).ConfigureAwait(false);
        return perSite.SelectMany(outcomes => outcomes).ToList();
    }

    private async Task<PairOutcome[]> RunSiteAsync(SiteConfig site, IReadOnlyList<WantedStamp> stamps, RunState run, CancellationToken ct)
    {
        var isService = site.IsService;
        var workers = site.Access == AccessMode.HipStampApi ? Math.Max(1, _settings.HipStampParallelRequests)
            : isService ? Math.Max(1, _settings.ApiParallelRequests) : 1;
        var delay = site.Access == AccessMode.HipStampApi ? _settings.HipStampDelayBetweenRequestsMs
            : isService ? _settings.ApiDelayBetweenRequestsMs : _settings.DelayBetweenRequestsMs;
        var outcomes = new PairOutcome[stamps.Count];
        var next = -1;
        var failuresInARow = 0;
        var pausesLeft = isService ? 0 : _settings.RateLimitMaxPauses;   // a service's allowance does not come back in minutes
        string? stopped = null;

        async Task WorkAsync()
        {
            var first = true;
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var index = Interlocked.Increment(ref next);
                if (index >= stamps.Count) return;
                var stamp = stamps[index];

                PairOutcome outcome;
                if (Volatile.Read(ref stopped) is { } reason)
                {
                    // Stop asking a site that keeps refusing; hammering it helps nobody.
                    outcome = Failed(site, stamp, reason);
                }
                else
                {
                    run.Report($"Searching {site.Name} for {stamp.Key}...");
                    if (!first && delay > 0) await Task.Delay(delay, ct).ConfigureAwait(false);
                    first = false;
                    outcome = await SearchPairAsync(site, stamp, ct).ConfigureAwait(false);

                    // "Too many requests" is a request to wait, so wait and ask again for the same stamp.
                    while (outcome.RateLimited && Volatile.Read(ref stopped) is null)
                    {
                        if (Interlocked.Decrement(ref pausesLeft) < 0)
                        {
                            Volatile.Write(ref stopped, $"not searched: {site.Name} answered \"too many requests\" (HTTP 429). Search again later; the searches already done are kept");
                            break;
                        }
                        run.Report($"{site.Name} answered \"too many requests\"; waiting {_settings.RateLimitPauseSeconds} seconds before carrying on with it.");
                        await Task.Delay(TimeSpan.FromSeconds(_settings.RateLimitPauseSeconds), ct).ConfigureAwait(false);
                        outcome = await SearchPairAsync(site, stamp, ct).ConfigureAwait(false);
                    }

                    if (outcome.Success) Volatile.Write(ref failuresInARow, 0);
                    else if (!outcome.RateLimited && Interlocked.Increment(ref failuresInARow) is var failures && failures >= _settings.MaxFailuresPerSite)
                        Volatile.Write(ref stopped, $"skipped after {failures} failures in a row on this site");
                }

                outcomes[index] = outcome;
                run.Finished(outcome);
            }
        }

        await Task.WhenAll(Enumerable.Range(0, Math.Min(workers, Math.Max(1, stamps.Count))).Select(_ => WorkAsync())).ConfigureAwait(false);
        return outcomes;
    }

    /// <summary>Counts finished searches across all websites and passes each one on.</summary>
    private sealed class RunState
    {
        private readonly int _total;
        private readonly IProgress<SearchProgress>? _progress;
        private readonly Action<PairOutcome>? _onOutcome;
        private int _done;

        public RunState(int total, IProgress<SearchProgress>? progress, Action<PairOutcome>? onOutcome)
        {
            _total = total;
            _progress = progress;
            _onOutcome = onOutcome;
        }

        public void Report(string message) => _progress?.Report(new SearchProgress(Volatile.Read(ref _done), _total, message));

        public void Finished(PairOutcome outcome)
        {
            _onOutcome?.Invoke(outcome);
            var done = Interlocked.Increment(ref _done);
            _progress?.Report(new SearchProgress(done, _total, outcome.Success
                ? $"{outcome.Site} / {outcome.WantedKey}: {outcome.Items.Count} listing(s)"
                : $"{outcome.Site} / {outcome.WantedKey}: FAILED - {outcome.Error}"));
        }
    }

    /// <summary>Searches one site for one stamp, by its number exactly as the wanted list gives it.</summary>
    public async Task<PairOutcome> SearchPairAsync(SiteConfig site, WantedStamp stamp, CancellationToken ct)
    {
        if (site.Access == AccessMode.EbayApi) return await SearchEbayAsync(site, stamp, ct).ConfigureAwait(false);
        if (site.Access == AccessMode.HipStampApi) return await SearchHipStampAsync(site, stamp, ct).ConfigureAwait(false);

        var fetcher = _access.FetcherFor(site.Access);
        if (fetcher is null) return Failed(site, stamp, "the built-in browser is not available");

        Regex pattern;
        try { pattern = ConfigValidator.CompileItemPattern(site.ItemLinkPattern); }
        catch (ArgumentException ex) { return Failed(site, stamp, "bad item link pattern: " + ex.Message); }

        var pages = SearchUrlBuilder.IsPaged(site) ? site.MaxPages : 1;
        var items = new List<FoundItem>();
        var seenKeys = new HashSet<string>();

        for (var page = 1; page <= pages; page++)
        {
            if (page > 1) await Task.Delay(_settings.DelayBetweenRequestsMs, ct).ConfigureAwait(false);

            Uri url;
            try { url = SearchUrlBuilder.Build(site, stamp, page); }
            catch (UriFormatException ex) { return Failed(site, stamp, "bad search address: " + ex.Message); }

            var fetched = await fetcher.GetAsync(url, ct).ConfigureAwait(false);
            if (!fetched.Ok) return Failed(site, stamp, $"{fetched.Describe()} from {url}", fetched.Status == TooManyRequests);

            IReadOnlyList<FoundItem> found;
            try { found = ListingExtractor.Extract(fetched.Html, fetched.FinalUri, pattern); }
            catch (RegexMatchTimeoutException) { return Failed(site, stamp, "item link pattern took too long to evaluate"); }

            // A bot-check page answers 200 with no listings; treating it as "nothing for sale"
            // would wrongly delete every saved listing for this stamp.
            if (found.Count == 0 && ListingExtractor.LooksLikeChallengePage(fetched.Html))
                return Failed(site, stamp, "the site answered with a bot-check page instead of results");

            var fresh = found.Where(f => seenKeys.Add(f.ItemKey)).ToList();
            if (fresh.Count == 0) break;
            items.AddRange(fresh.Where(f => Fits(site, stamp, f)));
        }

        return new PairOutcome { Site = site.Name, WantedKey = stamp.Key, Success = true, Items = items, SearchedUtc = DateTime.UtcNow };
    }

    private async Task<PairOutcome> SearchEbayAsync(SiteConfig site, WantedStamp stamp, CancellationToken ct)
    {
        if (_access.Ebay is null) return Failed(site, stamp, "the eBay API is not available");
        var result = await _access.Ebay.SearchAsync(
            SearchUrlBuilder.BuildQuery(site.QueryFormat, stamp), site.EbayMarketplaceId, site.EbayCategoryId, site.MaxPages, ct)
            .ConfigureAwait(false);
        if (!result.Ok) return Failed(site, stamp, result.Error, result.RateLimited);

        var items = result.Items
            .Where(i => Fits(site, stamp, i))
            .ToList();
        return new PairOutcome { Site = site.Name, WantedKey = stamp.Key, Success = true, Items = items, SearchedUtc = DateTime.UtcNow };
    }

    private async Task<PairOutcome> SearchHipStampAsync(SiteConfig site, WantedStamp stamp, CancellationToken ct)
    {
        if (_access.HipStamp is null) return Failed(site, stamp, "the HipStamp API is not available");
        var result = await _access.HipStamp.SearchAsync(SearchUrlBuilder.BuildQuery(site.QueryFormat, stamp), site.MaxPages, ct).ConfigureAwait(false);
        if (!result.Ok) return Failed(site, stamp, result.Error, result.RateLimited);

        var items = result.Items.Where(i => Fits(site, stamp, i)).ToList();
        return new PairOutcome { Site = site.Name, WantedKey = stamp.Key, Success = true, Items = items, SearchedUtc = DateTime.UtcNow };
    }

    private bool Fits(SiteConfig site, WantedStamp stamp, FoundItem item) =>
        (!site.RequireNumberInTitle || ScottNumber.IsMentionedIn(item.Title, stamp.Number))
        && (!_settings.MatchListingCountry || ListingCountry.Fits(item, stamp, _settings))
        && (!_settings.MatchIssueYear || IssueYear.Fits(item.Title, stamp, _settings));

    private static PairOutcome Failed(SiteConfig site, WantedStamp stamp, string error, bool rateLimited = false) =>
        new() { Site = site.Name, WantedKey = stamp.Key, Success = false, Error = error, RateLimited = rateLimited };
}
