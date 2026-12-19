namespace StampFinder.Core;

public enum AvailabilityState
{
    /// <summary>Nothing can be said: the stamp is not ticked, or a website has not answered for it yet.</summary>
    Unknown,

    /// <summary>At least one listing is saved for it.</summary>
    Listed,

    /// <summary>Every enabled website was asked, answered, and had none: not on the market at all.</summary>
    NoneFound,
}

/// <summary>How available one wanted stamp is, as the last searches found it.</summary>
public sealed record Availability(AvailabilityState State, int Listings, bool EverySiteAsked);

/// <summary>
/// Scarcity of a wanted stamp from the saved results. One listing and no listing are different
/// answers, and "no listing" is only ever said when every enabled website answered a search for
/// the stamp: a stamp not yet searched, or searched with a failure, is unknown, never "none".
/// </summary>
public static class StampAvailability
{
    /// <param name="listings">Saved listings found for this stamp (unwanted kinds of item already left out).</param>
    /// <param name="enabledSites">Names of the websites a search asks.</param>
    public static Availability Of(WantedStamp stamp, int listings, ResultsFile results, IReadOnlyCollection<string> enabledSites)
    {
        if (!stamp.Include) return new Availability(AvailabilityState.Unknown, 0, false);
        var everyAsked = enabledSites.Count > 0 && enabledSites.All(site => results.Searched.ContainsKey(ResultMerger.PairKey(site, stamp.Key)));
        if (listings > 0) return new Availability(AvailabilityState.Listed, listings, everyAsked);
        return new Availability(everyAsked ? AvailabilityState.NoneFound : AvailabilityState.Unknown, 0, everyAsked);
    }

    /// <summary>Order for sorting by scarcity: none found, then fewest listings first; unknown last.</summary>
    /// <summary>
    /// How many different listings each stamp has, by stamp key. A lot found for several stamps
    /// counts for each of them; the same item found twice for one stamp counts once.
    /// </summary>
    public static Dictionary<string, int> Counts(IEnumerable<Listing> listings, Func<string, bool> isExcluded) =>
        listings.Where(l => !isExcluded(l.Title))
            .GroupBy(l => l.WantedKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Select(l => l.Site + "|" + l.ItemKey).Distinct(StringComparer.OrdinalIgnoreCase).Count(), StringComparer.OrdinalIgnoreCase);

    public static long SortKey(Availability availability) => availability.State switch
    {
        AvailabilityState.NoneFound => 0,
        AvailabilityState.Listed => availability.Listings,
        _ => long.MaxValue,
    };
}
