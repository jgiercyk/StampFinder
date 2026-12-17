using System.Text.RegularExpressions;

namespace StampFinder.Core;

public sealed record SearchProgress(int Done, int Total, string Message);

/// <summary>Searches every enabled site for every wanted stamp, one request at a time.</summary>
public sealed class SearchRunner
{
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

    public async Task<List<PairOutcome>> RunAsync(
        IReadOnlyList<SiteConfig> sites, IReadOnlyList<WantedStamp> wanted,
        IProgress<SearchProgress>? progress, CancellationToken ct)
    {
        var active = sites.Where(s => s.Enabled && s.IsSearchable).ToList();
        wanted = wanted.Where(w => w.Include).ToList();
        var total = active.Count * wanted.Count;
        var outcomes = new List<PairOutcome>(total);
        var done = 0;
        var firstRequest = true;

        foreach (var site in active)
        {
            var failures = 0;
            foreach (var stamp in wanted)
            {
                ct.ThrowIfCancellationRequested();
                PairOutcome outcome;
                if (failures >= _settings.MaxFailuresPerSite)
                {
                    // Stop asking a site that keeps refusing; hammering it helps nobody.
                    outcome = Failed(site, stamp, $"skipped after {failures} failures on this site");
                }
                else
                {
                    progress?.Report(new SearchProgress(done, total, $"Searching {site.Name} for {stamp.Key}..."));
                    if (!firstRequest) await Task.Delay(_settings.DelayBetweenRequestsMs, ct).ConfigureAwait(false);
                    firstRequest = false;
                    outcome = await SearchPairAsync(site, stamp, ct).ConfigureAwait(false);
                    if (!outcome.Success) failures++;
                }

                outcomes.Add(outcome);
                done++;
                progress?.Report(new SearchProgress(done, total, outcome.Success
                    ? $"{site.Name} / {stamp.Key}: {outcome.Items.Count} listing(s)"
                    : $"{site.Name} / {stamp.Key}: FAILED - {outcome.Error}"));
            }
        }
        return outcomes;
    }

    /// <summary>
    /// Searches one site for one stamp. A lettered number ("4546g") is one stamp of a set: the
    /// set ("4546") is searched for as well and both answers are returned together. If either
    /// search fails the pair fails, so a half answer never removes saved listings.
    /// </summary>
    public async Task<PairOutcome> SearchPairAsync(SiteConfig site, WantedStamp stamp, CancellationToken ct)
    {
        var own = await SearchNumberAsync(site, stamp, stamp, ct).ConfigureAwait(false);
        if (!own.Success || ScottNumber.SetOf(stamp.Number, _settings) is not { } set) return own;

        await Task.Delay(_settings.DelayBetweenRequestsMs, ct).ConfigureAwait(false);
        var whole = await SearchNumberAsync(site, stamp, new WantedStamp { Country = stamp.Country, Number = set, Notes = stamp.Notes }, ct).ConfigureAwait(false);
        if (!whole.Success) return Failed(site, stamp, $"the search for its set {set} failed: {whole.Error}");

        var seen = own.Items.Select(i => i.ItemKey).ToHashSet();
        var items = own.Items.Concat(whole.Items.Where(i => seen.Add(i.ItemKey))).ToList();
        return new PairOutcome { Site = site.Name, WantedKey = stamp.Key, Success = true, Items = items };
    }

    /// <param name="stamp">The wanted stamp the answer is for.</param>
    /// <param name="asked">What the site is asked for: the stamp itself, or the set it is in.</param>
    private async Task<PairOutcome> SearchNumberAsync(SiteConfig site, WantedStamp stamp, WantedStamp asked, CancellationToken ct)
    {
        if (site.Access == AccessMode.EbayApi) return await SearchEbayAsync(site, stamp, asked, ct).ConfigureAwait(false);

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
            try { url = SearchUrlBuilder.Build(site, asked, page); }
            catch (UriFormatException ex) { return Failed(site, stamp, "bad search address: " + ex.Message); }

            var fetched = await fetcher.GetAsync(url, ct).ConfigureAwait(false);
            if (!fetched.Ok) return Failed(site, stamp, $"{fetched.Describe()} from {url}");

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

        return new PairOutcome { Site = site.Name, WantedKey = stamp.Key, Success = true, Items = items };
    }

    private async Task<PairOutcome> SearchEbayAsync(SiteConfig site, WantedStamp stamp, WantedStamp asked, CancellationToken ct)
    {
        if (_access.Ebay is null) return Failed(site, stamp, "the eBay API is not available");
        var result = await _access.Ebay.SearchAsync(
            SearchUrlBuilder.BuildQuery(site.QueryFormat, asked), site.EbayMarketplaceId, site.EbayCategoryId, site.MaxPages, ct)
            .ConfigureAwait(false);
        if (!result.Ok) return Failed(site, stamp, result.Error);

        var items = result.Items
            .Where(i => Fits(site, stamp, i))
            .ToList();
        return new PairOutcome { Site = site.Name, WantedKey = stamp.Key, Success = true, Items = items };
    }

    private bool Fits(SiteConfig site, WantedStamp stamp, FoundItem item) =>
        (!site.RequireNumberInTitle || ScottNumber.IsMentionedIn(item.Title, stamp.Number) || ScottNumber.NamesOnlyTheSetOf(item.Title, stamp.Number, _settings))
        && (!_settings.MatchListingCountry || ListingCountry.Fits(item, stamp, _settings))
        && (!_settings.MatchIssueYear || IssueYear.Fits(item.Title, stamp, _settings));

    private static PairOutcome Failed(SiteConfig site, WantedStamp stamp, string error) =>
        new() { Site = site.Name, WantedKey = stamp.Key, Success = false, Error = error };
}
