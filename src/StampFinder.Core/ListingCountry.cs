namespace StampFinder.Core;

/// <summary>
/// Tells whether a listing found for a wanted stamp is a stamp of the wanted country.
/// Every country numbers its stamps from 1, so "Scott 1042" alone fits a United States,
/// a Ghana and a United Nations stamp; a website's search returns all three.
/// </summary>
public static class ListingCountry
{
    // Sellers shorten "Marshall Islands" to "Marshall Is." or "Marshall Isl".
    private const string IslandsEnding = " Islands";
    private static readonly string[] IslandsShortEndings = { " Is", " Isl", " Island" };

    /// <summary>
    /// A stamp of another country: the title or the category the seller filed it under must name
    /// the country (or one of its other names). A listing filed under the home country is only
    /// kept when its title names the wanted country and not the home one (a possession such as
    /// the Marshall Islands is filed under the United States).
    /// A home-country stamp: kept unless the category names another country; home titles seldom
    /// name the country and often name places that are also countries ("New Mexico", "Georgia").
    /// </summary>
    public static bool Fits(FoundItem listing, WantedStamp stamp, AppSettings settings)
    {
        var wanted = (stamp.Country ?? "").Trim();
        if (wanted.Length == 0) return true;
        var title = listing.Title ?? "";
        var categories = (listing.Format ?? "").Split(" > ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var filedAtHome = categories.Any(c => settings.HomeCountryNames.Contains(c, StringComparer.OrdinalIgnoreCase));

        var isHome = string.Equals(wanted, settings.DefaultCountry, StringComparison.OrdinalIgnoreCase)
                     || settings.HomeCountryNames.Contains(wanted, StringComparer.OrdinalIgnoreCase);
        if (isHome)
            return filedAtHome || !categories.Any(c => settings.TopicCountryNames.Any(n => StartsWithName(c, n)));

        var names = new List<string> { wanted };
        if (wanted.EndsWith(IslandsEnding, StringComparison.OrdinalIgnoreCase))
            names.AddRange(IslandsShortEndings.Select(e => wanted[..^IslandsEnding.Length] + e));
        var others = settings.CountryOtherNames.FirstOrDefault(p => string.Equals(p.Key, wanted, StringComparison.OrdinalIgnoreCase));
        if (others.Value is not null) names.AddRange(others.Value);
        names = names.Select(n => n.Trim()).Where(n => n.Length > 0).ToList();

        // A short all-capital name ("UN", "GB") is also an everyday word in lower case, so it must be written that way.
        static bool Names(string text, string name) => TopicSuggester.IndexOfWord(text, name, caseSensitive: name.ToUpperInvariant() == name) >= 0;
        // "CHINA TAIWAN Sc#3851" is Taiwan's: such a name for another country rules the listing out.
        if (settings.CountryNamesThatDecide.Any(d => Names(title, d) && !names.Contains(d, StringComparer.OrdinalIgnoreCase))) return false;
        var inTitle = names.Any(n => Names(title, n));
        if (filedAtHome) return inTitle && !settings.HomeCountryNames.Any(h => Names(title, h));
        return inTitle || names.Any(n => categories.Any(c => StartsWithName(c, n)));
    }

    private static bool StartsWithName(string category, string name) =>
        category.StartsWith(name, StringComparison.OrdinalIgnoreCase) && (category.Length == name.Length || !char.IsLetter(category[name.Length]));
}
