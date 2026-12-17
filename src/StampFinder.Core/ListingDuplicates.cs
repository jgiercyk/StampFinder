namespace StampFinder.Core;

/// <summary>
/// One listing can be found for several wanted stamps: a set "1983-1987" for each of its stamps,
/// or a listing of "1987" for both 1987 and the lettered 1987a. It is shown once, under the stamp
/// whose own number the title names, and failing that under the first of them on the wanted list.
/// </summary>
public static class ListingDuplicates
{
    public static List<Listing> Distinct(IEnumerable<Listing> listings, IReadOnlyList<WantedStamp> wanted)
    {
        var order = new Dictionary<string, (int At, string Number)>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < wanted.Count; i++) order.TryAdd(wanted[i].Key, (i, wanted[i].Number));

        (int NotNamed, int At, long Id) Rank(Listing l)
        {
            var known = order.TryGetValue(l.WantedKey, out var stamp);
            return (known && ScottNumber.IsMentionedIn(l.Title, stamp.Number) ? 0 : 1, known ? stamp.At : int.MaxValue, l.Id);
        }

        var all = listings.ToList();
        var best = all.GroupBy(l => l.Site + "|" + l.ItemKey, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderBy(Rank).First()).ToHashSet();
        return all.Where(best.Contains).ToList();
    }
}
