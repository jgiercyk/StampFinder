using System.Globalization;
using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>
/// A stamp suggested for a topic: listed by a dealer catalogue under the topic's search words, or
/// named in the titles of marketplace listings filed under the topic (Sellers says by how many sellers).
/// </summary>
/// <param name="Country">Empty when the source only lists the suggestion country's stamps (the catalogue).</param>
public sealed record SuggestedStamp(string Number, string Description, string PageUrl, int Sellers = 0, string Country = "");

/// <summary>
/// Suggests stamps for a topic. The topic names come from a public topic index (the American
/// Topical Association's list of checklist topics: names only, the checklists themselves are
/// not read). The stamps come from searching a dealer catalogue for the topic's words and
/// reading the Scott number each picture is captioned with ("1260 - 1964 5c Amateur Radio").
/// Suggestions are a starting point for the collector to pick from, not a complete checklist.
/// </summary>
public static class TopicSuggester
{
    private const string TopicPartSeparator = " - ";
    private static readonly char[] WordSeparators = { '/', ',', ';' };
    private static readonly Regex Bracketed = new(@"\(([^)]*)\)", RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);

    /// <summary>The topic names in the index page, in page order, without repeats.</summary>
    public static IReadOnlyList<string> TopicNames(string html, AppSettings settings)
    {
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in ListingExtractor.Parse(html).QuerySelectorAll(settings.TopicIndexNameSelector))
        {
            // Only names on a line that carries the index's marker are topics; other bold text is not.
            if (!(name.ParentElement?.TextContent ?? "").Contains(settings.TopicIndexMarker, StringComparison.OrdinalIgnoreCase)) continue;
            var text = Regex.Replace(name.TextContent, @"\s+", " ", RegexOptions.None, ConfigValidator.RegexTimeout).Trim();
            if (text.Length > 0 && seen.Add(text)) names.Add(text);
        }
        return names;
    }

    /// <summary>
    /// Words to search a catalogue with for a topic name: the last part of the name, split at "/",
    /// plus what it gives in brackets. "Space - Space Stations (Skylab, ISS, etc.)" gives
    /// "Space Stations", "Skylab", "ISS"; "Animals - Dolphins / Porpoises" gives both animals.
    /// </summary>
    public static IReadOnlyList<string> KeywordsFor(string topic, AppSettings settings)
    {
        var last = (topic ?? "").Split(TopicPartSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault() ?? "";
        var bracketed = Bracketed.Matches(last).Select(m => m.Groups[1].Value);
        var parts = new[] { Bracketed.Replace(last, " ") }.Concat(bracketed)
            .SelectMany(p => p.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(p => p.Trim().TrimEnd('.').Trim())
            .Where(p => p.Length > 0 && !settings.TopicFillerWords.Contains(p, StringComparer.OrdinalIgnoreCase));
        return parts.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// The catalogue numbers named in the titles of listings filed under a topic, each with one
    /// listing as an example, those named by the most sellers first. Sellers are counted, not
    /// listings: one seller filing a run of unrelated stamps under the topic is not a suggestion.
    /// Numbers named by fewer than minSellers sellers are left out. A listing without a seller
    /// name counts as its own seller.
    /// </summary>
    /// <param name="worldwide">
    /// False: every listing is a stamp of the suggestion country (the listings came from that country's category).
    /// True: each listing's country is worked out by <see cref="CountryOf"/>; listings whose country
    /// cannot be told, or that quote another catalogue's numbers, are left out.
    /// </param>
    public static IReadOnlyList<SuggestedStamp> FromListingTitles(IEnumerable<FoundItem> listings, AppSettings settings, int minSellers, bool worldwide = false)
    {
        var inTitle = new Regex(settings.TitleScottNumberPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
        var inForeignTitle = new Regex(settings.TitleForeignScottNumberPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
        var telegraphInTitle = new Regex(settings.TitleTelegraphNumberPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
        var shape = new Regex(settings.TopicNumberPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
        var found = new Dictionary<string, (string Country, string Number, FoundItem Example, HashSet<string> Sellers)>(StringComparer.OrdinalIgnoreCase);
        foreach (var listing in listings)
        {
            var country = settings.TopicSuggestionCountry;
            if (worldwide)
            {
                // Found by a word in the title, not filed under the topic: a cover's title has the word for its envelope.
                if (settings.TopicSuggestionSkipWords.Any(w => IndexOfWord(listing.Title ?? "", w, caseSensitive: false) >= 0)) continue;
                if (settings.TitleOtherCatalogWords.Any(w => IndexOfWord(listing.Title ?? "", w, caseSensitive: true) >= 0)) continue;
                if (CountryOf(listing, settings) is not { } told) continue;
                country = told;
            }
            var isHome = string.Equals(country, settings.TopicSuggestionCountry, StringComparison.OrdinalIgnoreCase)
                         || string.Equals(country, settings.DefaultCountry, StringComparison.OrdinalIgnoreCase);
            // Telegraph numbers ("16T99") are the home catalogue's own shape, which the usual title pattern does not read.
            var named = (isHome ? inTitle : inForeignTitle).Matches(listing.Title ?? "").Select(m => m.Groups[1].Value);
            if (isHome) named = named.Concat(telegraphInTitle.Matches(listing.Title ?? "").Select(m => m.Groups[1].Value.ToUpperInvariant()));
            var numbers = named
                .Where(n => shape.IsMatch(n) && ScottNumber.IsValid(n) && !IsHouseNumber(n, settings))
                .Distinct(StringComparer.OrdinalIgnoreCase);
            var seller = string.IsNullOrWhiteSpace(listing.Seller) ? listing.ItemKey : listing.Seller.Trim();
            foreach (var number in numbers)
            {
                var key = country + "|" + number;
                if (!found.TryGetValue(key, out var seen))
                    found[key] = seen = (country, number, listing, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                seen.Sellers.Add(seller);
            }
        }
        return found.Values.Where(f => f.Sellers.Count >= minSellers)
            .OrderByDescending(f => f.Sellers.Count).ThenBy(f => f.Country, StringComparer.OrdinalIgnoreCase).ThenBy(f => f.Number, StringComparer.OrdinalIgnoreCase)
            .Select(f => new SuggestedStamp(f.Number, f.Example.Title, f.Example.Url, f.Sellers.Count, f.Country))
            .ToList();
    }

    /// <summary>
    /// The country a marketplace listing's stamp belongs to, or null when it cannot be told.
    /// The category the seller filed it under decides for the home country ("United States"),
    /// because home-country titles name states and places that are also countries ("Georgia").
    /// Otherwise the first country named in the title, and failing that the country category.
    /// </summary>
    public static string? CountryOf(FoundItem listing, AppSettings settings)
    {
        var categories = (listing.Format ?? "").Split(" > ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (categories.Any(c => settings.HomeCountryNames.Contains(c, StringComparer.OrdinalIgnoreCase))) return settings.DefaultCountry;

        var title = listing.Title ?? "";
        var deciding = settings.CountryNamesThatDecide.FirstOrDefault(n => IndexOfWord(title, n, caseSensitive: false) >= 0);
        if (deciding is not null)
            return settings.TopicCountryNames.Contains(deciding, StringComparer.OrdinalIgnoreCase) ? deciding : CountryWithOtherName(deciding, settings) ?? deciding;
        (int At, int Length, string Country)? first = null;
        void Consider(string name, string country, bool caseSensitive)
        {
            var at = IndexOfWord(title, name, caseSensitive);
            if (at < 0) return;
            if (first is null || at < first.Value.At || (at == first.Value.At && name.Length > first.Value.Length)) first = (at, name.Length, country);
        }
        foreach (var name in settings.TopicCountryNames) Consider(name, name, caseSensitive: false);
        // "US" is also an everyday word, so short all-capital names must be written that way.
        foreach (var name in settings.HomeCountryNames) Consider(name, settings.DefaultCountry, caseSensitive: name.ToUpperInvariant() == name);
        if (first is not null) return first.Value.Country;

        foreach (var category in categories.Reverse())
        {
            var named = settings.TopicCountryNames
                .Where(n => category.StartsWith(n, StringComparison.OrdinalIgnoreCase) && (category.Length == n.Length || !char.IsLetter(category[n.Length])))
                .OrderByDescending(n => n.Length).FirstOrDefault();
            if (named is not null) return named;
        }
        return null;
    }

    private static string? CountryWithOtherName(string name, AppSettings settings) =>
        settings.CountryOtherNames.Where(p => settings.TopicCountryNames.Contains(p.Key, StringComparer.OrdinalIgnoreCase)
                                              && p.Value.Contains(name, StringComparer.OrdinalIgnoreCase))
            .Select(p => p.Key).FirstOrDefault();

    /// <summary>Where a word or phrase stands on its own in the text (not inside a longer word); -1 when it does not.</summary>
    internal static int IndexOfWord(string text, string word, bool caseSensitive)
    {
        if (string.IsNullOrWhiteSpace(word)) return -1;
        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        for (var at = text.IndexOf(word, comparison); at >= 0; at = text.IndexOf(word, at + 1, comparison))
        {
            var end = at + word.Length;
            if ((at == 0 || !char.IsLetterOrDigit(text[at - 1])) && (end == text.Length || !char.IsLetterOrDigit(text[end]))) return at;
        }
        return -1;
    }

    /// <summary>The eBay topic a topic's search words point at: the one whose name is one of the words, else one sharing a word with them; null when none does.</summary>
    public static string? MatchingTopic(IEnumerable<string> keywords, IEnumerable<string> topics)
    {
        var words = keywords.Select(k => k.Trim()).Where(k => k.Length > 0).ToList();
        var names = topics.ToList();
        static string Singular(string word) => word.EndsWith("s", StringComparison.OrdinalIgnoreCase) && word.Length > 3 ? word[..^1] : word;
        static IEnumerable<string> Parts(string text) => text.Split(new[] { ' ', ',', '/', '-' }, StringSplitOptions.RemoveEmptyEntries).Select(Singular);
        return names.FirstOrDefault(n => words.Any(w => string.Equals(Singular(w), Singular(n), StringComparison.OrdinalIgnoreCase)))
            ?? names.FirstOrDefault(n => words.Any(w => Parts(w).Intersect(Parts(n), StringComparer.OrdinalIgnoreCase).Any()));
    }

    private static bool IsHouseNumber(string number, AppSettings settings)
    {
        var letters = new string(number.TakeWhile(char.IsLetter).ToArray());
        return letters.Length > 0 && settings.TopicHouseNumberPrefixes.Contains(letters, StringComparer.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<string> SplitKeywords(string text) =>
        (text ?? "").Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static Uri PageUrl(AppSettings settings, string keyword, int page) =>
        new(settings.TopicSearchUrlTemplate
            .Replace("{query}", Uri.EscapeDataString(keyword.Trim()))
            .Replace("{page}", page.ToString(CultureInfo.InvariantCulture)));

    /// <summary>
    /// The country a catalogue caption names right after the year ("2000 Marshall Islands",
    /// "1985 China, People's Republic of"); empty for the catalogue's own country, whose
    /// captions give a face value or a subject there ("1992 29c Wild Animals: Giant Panda").
    /// </summary>
    public static string CatalogCountry(string description, AppSettings settings)
    {
        var caption = Regex.Match(description ?? "", settings.CatalogForeignCaptionPattern, RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
        if (!caption.Success) return "";
        var rest = caption.Groups[1].Value.TrimStart();
        return settings.TopicCountryNames
            .Where(n => rest.StartsWith(n, StringComparison.OrdinalIgnoreCase) && (rest.Length == n.Length || !char.IsLetterOrDigit(rest[n.Length])))
            .OrderByDescending(n => n.Length).FirstOrDefault() ?? "";
    }

    /// <summary>
    /// The single stamps captioned on a catalogue results page; sets and coins are left out by the
    /// number pattern. A stamp of another country carries that country and may share its number with a home one.
    /// </summary>
    public static IReadOnlyList<SuggestedStamp> FromCatalogPage(string html, Uri pageUri, AppSettings settings)
    {
        var number = new Regex(settings.TopicNumberPattern, RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
        var stamps = new List<SuggestedStamp>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var image in ListingExtractor.Parse(html).QuerySelectorAll("img[alt]"))
        {
            var caption = (image.GetAttribute("alt") ?? "").Trim();
            var cut = caption.IndexOf(settings.CatalogPictureCaptionSeparator, StringComparison.Ordinal);
            if (cut <= 0) continue;
            var scott = caption[..cut].Trim();
            if (!number.IsMatch(scott) || !ScottNumber.IsValid(scott) || IsHouseNumber(scott, settings)) continue;
            var description = caption[(cut + settings.CatalogPictureCaptionSeparator.Length)..].Trim();
            var country = CatalogCountry(description, settings);
            var letters = new string(scott.TakeWhile(char.IsLetter).ToArray());
            var issuer = settings.CatalogCountryPrefixes.FirstOrDefault(p => string.Equals(p.Key, letters, StringComparison.OrdinalIgnoreCase));
            if (issuer.Key is not null && scott.Length > letters.Length) (country, scott) = (issuer.Value, scott[letters.Length..]);
            if (!seen.Add(country + "|" + scott)) continue;
            stamps.Add(new SuggestedStamp(scott, description, CatalogPictureFinder.ProductPageFor(image, pageUri), Country: country));
        }
        return stamps;
    }
}
