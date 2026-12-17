namespace StampFinder.Core;

/// <summary>
/// Chooses a seller's photo to stand in for a stamp's picture when the catalogue has none: from the
/// listings a website returned for that stamp, those that have a photo and name the stamp's number
/// in the title. Listings that name the country and are a single stamp come first, because a lot
/// or cover photo shows more than the one stamp.
/// </summary>
public static class ListingPictureFinder
{
    public static IReadOnlyList<StampPicture> Candidates(IEnumerable<FoundItem> items, WantedStamp stamp, ListingClassifier classifier) =>
        items
            .Where(i => SearchUrlBuilder.IsHttpUrl(i.ImageUrl, out _)
                && ScottNumber.IsMentionedIn(i.Title, stamp.Number)
                && !classifier.IsExcluded(i.Title))
            .OrderBy(i => i.Title.Contains(stamp.Country.Trim(), StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(i => classifier.Classify(i.Title, stamp.Number, i.Condition, i.Format).Type == ListingType.Individual ? 0 : 1)
            .Select(i => new StampPicture(i.Title, i.ImageUrl, i.Url))
            .ToList();
}
