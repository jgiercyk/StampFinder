using System.Text.RegularExpressions;

namespace StampFinder.Core;

public sealed record SearchProgress(int Done, int Total, string Message);

/// <summary>Searches every enabled site for every wanted stamp, one request at a time.</summary>
public sealed class SearchRunner
{
    private readonly IPageFetcher _fetcher;
    private readonly AppSettings _settings;

    public SearchRunner(IPageFetcher fetcher, AppSettings settings)
    {
        _fetcher = fetcher;
        _settings = settings;
    }

    public async Task<List<PairOutcome>> RunAsync(
        IReadOnlyList<SiteConfig> sites, IReadOnlyList<WantedStamp> wanted,
        IProgress<SearchProgress>? progress, CancellationToken ct)
    {
        var active = sites.Where(s => s.Enabled && s.IsSearchable).ToList();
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

    public async Task<PairOutcome> SearchPairAsync(SiteConfig site, WantedStamp stamp, CancellationToken ct)
    {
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

            var fetched = await _fetcher.GetAsync(url, ct).ConfigureAwait(false);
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
            items.AddRange(fresh.Where(f => !site.RequireNumberInTitle || ScottNumber.IsMentionedIn(f.Title, stamp.Number)));
        }

        return new PairOutcome { Site = site.Name, WantedKey = stamp.Key, Success = true, Items = items };
    }

    private static PairOutcome Failed(SiteConfig site, WantedStamp stamp, string error) =>
        new() { Site = site.Name, WantedKey = stamp.Key, Success = false, Error = error };
}
