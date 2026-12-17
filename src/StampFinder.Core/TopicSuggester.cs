using System.Globalization;
using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>A stamp a dealer catalogue lists under a topic's search words.</summary>
public sealed record SuggestedStamp(string Number, string Description, string PageUrl);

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

    public static IReadOnlyList<string> SplitKeywords(string text) =>
        (text ?? "").Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static Uri PageUrl(AppSettings settings, string keyword, int page) =>
        new(settings.TopicSearchUrlTemplate
            .Replace("{query}", Uri.EscapeDataString(keyword.Trim()))
            .Replace("{page}", page.ToString(CultureInfo.InvariantCulture)));

    /// <summary>The single stamps captioned on a catalogue results page; sets, coins and foreign items are left out by the number pattern.</summary>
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
            if (!number.IsMatch(scott) || !ScottNumber.IsValid(scott)) continue;
            var letters = new string(scott.TakeWhile(char.IsLetter).ToArray());
            if (letters.Length > 0 && settings.TopicHouseNumberPrefixes.Contains(letters, StringComparer.OrdinalIgnoreCase)) continue;
            if (!seen.Add(scott)) continue;
            var description = caption[(cut + settings.CatalogPictureCaptionSeparator.Length)..].Trim();
            stamps.Add(new SuggestedStamp(scott, description, CatalogPictureFinder.ProductPageFor(image, pageUri)));
        }
        return stamps;
    }
}
