namespace StampFinder.Core;

/// <summary>What one search of one site for one wanted stamp produced.</summary>
public sealed class PairOutcome
{
    public string Site { get; init; } = "";
    public string WantedKey { get; init; } = "";
    public bool Success { get; init; }
    public string Error { get; init; } = "";
    public IReadOnlyList<FoundItem> Items { get; init; } = Array.Empty<FoundItem>();

    /// <summary>The site answered "too many requests" (HTTP 429): it wants a pause, it has not failed.</summary>
    public bool RateLimited { get; init; }

    /// <summary>When this search was made; a merge uses its own time when this is not given.</summary>
    public DateTime? SearchedUtc { get; init; }
}

public sealed class MergeResult
{
    public ResultsFile Results { get; init; } = new();
    public int Added { get; init; }

    /// <summary>Of the added listings, those that are a known item listed again on a later day.</summary>
    public int Relisted { get; init; }
    public int Removed { get; init; }
    public int Unchanged { get; init; }

    /// <summary>Listings carried over because their site/stamp search failed or did not run.</summary>
    public int CarriedOver { get; init; }
}

/// <summary>
/// Turns the previous results plus a search's outcomes into the new results:
/// listings no longer returned are dropped, listings returned for the first time are marked new.
/// Each listing has an application Id (primary key) and a business key (website, item, listing day).
/// A site/stamp pair with no outcome at all was not searched this time (searched recently, or the
/// search was stopped first): its listings stay exactly as they were, "new" mark included.
/// </summary>
public static class ResultMerger
{
    private const string ListedDayFormat = "yyyy-MM-dd";
    private const string UndatedMark = "undated";

    public static MergeResult Merge(ResultsFile previous, IReadOnlyCollection<PairOutcome> outcomes, AppConfig config, DateTime nowUtc)
    {
        var siteNames = new HashSet<string>(config.Sites.Select(s => s.Name), StringComparer.OrdinalIgnoreCase);
        // Only stamps ticked for searching keep results: a finished search leaves nothing behind for the others.
        var wantedKeys = new HashSet<string>(config.ActiveWanted.Where(w => w.Include).Select(w => w.Key));
        var succeeded = outcomes.Where(o => o.Success).ToDictionary(o => PairKey(o.Site, o.WantedKey), StringComparer.OrdinalIgnoreCase);
        var attempted = new HashSet<string>(outcomes.Select(o => PairKey(o.Site, o.WantedKey)), StringComparer.OrdinalIgnoreCase);

        var merged = new List<Listing>();
        int added = 0, removed = 0, unchanged = 0, carried = 0, relisted = 0;
        var nextId = AssignIds(previous);

        var previousByPair = previous.Listings
            .GroupBy(l => PairKey(l.Site, l.WantedKey), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        foreach (var (pairKey, oldListings) in previousByPair)
        {
            if (succeeded.ContainsKey(pairKey)) continue;

            var sample = oldListings[0];
            if (!siteNames.Contains(sample.Site) || !wantedKeys.Contains(sample.WantedKey))
            {
                removed += oldListings.Count;
                continue;
            }

            // A failed search proves nothing about these listings, so they stay; they are no longer
            // "new" because the stamp was asked for again and they did not first appear this time.
            // A pair that was not asked for at all (searched recently, or the search was stopped
            // before reaching it) is left exactly as it was.
            var asked = attempted.Contains(pairKey);
            foreach (var listing in oldListings)
            {
                if (asked) listing.IsNew = false;
                merged.Add(listing);
                carried++;
            }
        }

        foreach (var (pairKey, outcome) in succeeded)
        {
            var old = previousByPair.TryGetValue(pairKey, out var list)
                ? list.GroupBy(l => l.ItemKey).ToDictionary(g => g.Key, g => g.First())
                : new Dictionary<string, Listing>();

            var seen = new HashSet<string>();
            var searchedUtc = outcome.SearchedUtc ?? nowUtc;
            foreach (var item in outcome.Items)
            {
                // A listing the user cannot open is useless; every stored listing links to its own page.
                if (!SearchUrlBuilder.IsHttpUrl(item.Url, out _)) continue;
                if (!seen.Add(item.ItemKey)) continue;
                old.TryGetValue(item.ItemKey, out var existing);
                var listed = item.ListedUtc ?? existing?.ListedUtc;
                var businessKey = BusinessKeyFor(outcome.Site, item.ItemKey, listed);
                // The same item listed again on a later day is a new listing. A listing whose date
                // was not known before keeps its identity when the date first becomes known.
                var isRelisting = existing is not null && existing.ListedUtc is not null && existing.BusinessKey != businessKey;
                var isNew = existing is null || isRelisting;
                merged.Add(new Listing
                {
                    Id = isNew ? nextId++ : existing!.Id,
                    BusinessKey = businessKey,
                    ListedUtc = listed,
                    Site = outcome.Site,
                    WantedKey = outcome.WantedKey,
                    ItemKey = item.ItemKey,
                    Seller = item.Seller,
                    SourceCondition = item.Condition,
                    SourceFormat = item.Format,
                    Title = item.Title,
                    Price = item.Price,
                    Url = item.Url,
                    // A search that returns the listing without its picture does not lose the one already known.
                    ImageUrl = item.ImageUrl.Length > 0 ? item.ImageUrl : existing?.ImageUrl ?? "",
                    FirstSeenUtc = isNew ? searchedUtc : existing!.FirstSeenUtc,
                    IsNew = isNew,
                });
                if (isRelisting) relisted++;
                if (isNew) added++; else unchanged++;
            }
            removed += old.Keys.Count(k => !seen.Contains(k));
        }

        var status = new Dictionary<string, SiteStatus>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, old) in previous.SiteStatus)
            if (siteNames.Contains(name)) status[name] = old;
        foreach (var group in outcomes.GroupBy(o => o.Site, StringComparer.OrdinalIgnoreCase))
            status[group.Key] = Summarize(group.ToList(), nowUtc);

        // When each pair was last searched: kept for pairs still wanted, renewed by every success.
        var searched = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        foreach (var (pairKey, when) in previous.Searched)
            if (SplitPairKey(pairKey) is var (site, wantedKey) && siteNames.Contains(site) && wantedKeys.Contains(wantedKey)) searched[pairKey] = when;
        foreach (var (pairKey, outcome) in succeeded)
            searched[pairKey] = outcome.SearchedUtc ?? nowUtc;

        return new MergeResult
        {
            Results = new ResultsFile { LastSearchUtc = nowUtc, Listings = merged, SiteStatus = status, NextListingId = nextId, Searched = searched },
            Added = added,
            Relisted = relisted,
            Removed = removed,
            Unchanged = unchanged,
            CarriedOver = carried,
        };
    }

    public static string BusinessKeyFor(string site, string itemKey, DateTime? listedUtc) =>
        $"{site}|{itemKey}|{(listedUtc is { } when ? when.ToString(ListedDayFormat, System.Globalization.CultureInfo.InvariantCulture) : UndatedMark)}";

    /// <summary>
    /// Gives every stored listing an Id and a business key if it has none (results saved before
    /// these existed) and returns the next free Id. Safe to call repeatedly.
    /// </summary>
    public static long AssignIds(ResultsFile results)
    {
        var next = Math.Max(results.NextListingId, results.Listings.Select(l => l.Id).DefaultIfEmpty(0).Max() + 1);
        foreach (var listing in results.Listings)
        {
            if (listing.Id <= 0) listing.Id = next++;
            if (listing.BusinessKey.Length == 0) listing.BusinessKey = BusinessKeyFor(listing.Site, listing.ItemKey, listing.ListedUtc);
        }
        results.NextListingId = next;
        return next;
    }

    /// <summary>Drops listings and statuses whose website is no longer configured or whose stamp is not on the list in use.</summary>
    public static int Prune(ResultsFile results, AppConfig config)
    {
        var siteNames = new HashSet<string>(config.Sites.Select(s => s.Name), StringComparer.OrdinalIgnoreCase);
        var wantedKeys = new HashSet<string>(config.ActiveWanted.Select(w => w.Key));
        foreach (var name in results.SiteStatus.Keys.Where(k => !siteNames.Contains(k)).ToList())
            results.SiteStatus.Remove(name);
        foreach (var pairKey in results.Searched.Keys
                     .Where(k => !(SplitPairKey(k) is var (site, wantedKey) && siteNames.Contains(site) && wantedKeys.Contains(wantedKey))).ToList())
            results.Searched.Remove(pairKey);
        return results.Listings.RemoveAll(l =>
            !siteNames.Contains(l.Site) || !wantedKeys.Contains(l.WantedKey) || !SearchUrlBuilder.IsHttpUrl(l.Url, out _));
    }

    private static SiteStatus Summarize(List<PairOutcome> outcomes, DateTime nowUtc)
    {
        var failed = outcomes.Where(o => !o.Success).ToList();
        var listings = outcomes.Where(o => o.Success).Sum(o => o.Items.Count);
        var message = failed.Count == 0
            ? $"OK - {listings} listing(s) for {outcomes.Count} stamp(s)"
            : $"FAILED for {failed.Count} of {outcomes.Count} stamp(s): {failed[0].Error}";
        return new SiteStatus { LastSearchUtc = nowUtc, Ok = failed.Count == 0, Message = message };
    }

    private const char PairSeparator = '\u001f';

    /// <summary>One website/stamp search, as a key.</summary>
    public static string PairKey(string site, string wantedKey) => site + PairSeparator + wantedKey;

    private static (string Site, string WantedKey) SplitPairKey(string pairKey)
    {
        var at = pairKey.IndexOf(PairSeparator);
        return at < 0 ? (pairKey, "") : (pairKey[..at], pairKey[(at + 1)..]);
    }

    /// <summary>Whether this website/stamp search succeeded recently enough to be left alone.</summary>
    public static bool IsFresh(ResultsFile results, string site, string wantedKey, DateTime nowUtc, TimeSpan freshFor) =>
        freshFor > TimeSpan.Zero
        && results.Searched.TryGetValue(PairKey(site, wantedKey), out var when)
        && nowUtc - when < freshFor;
}
