using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>What a listing title offers, as far as the wanted stamp is concerned.</summary>
public enum ListingKind
{
    /// <summary>One stamp.</summary>
    Single,
    /// <summary>A run of catalogue numbers that includes the wanted one ("#1230-1260").</summary>
    Range,
    /// <summary>Several stamps: a multiple of one stamp (pair, block, sheet) or a collection, lot, set...</summary>
    Group,
}

/// <summary>
/// Classifies a listing title. A title naming a run of catalogue numbers that covers the wanted
/// number is a Range, whatever else it says. Otherwise a title containing one of the configured
/// group or multiple words (whole words, singular or plural) is a Group. A word from the
/// "numbered label" list directly followed by a number is an auction label, not a group:
/// "Lot 126 United States #65" is one stamp, "Lot of 12" is a group. Separately, IsExcluded says
/// whether a title is something the user does not want listed at all.
/// </summary>
public sealed class GroupListingDetector
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);
    private const string NotInsideAWord = @"(?![\p{L}\p{N}])";
    private const string NotAfterAWord = @"(?<![\p{L}\p{N}])";
    private const string NotANumberedLabel = @"(?!\s*(?:#|no\.?|number)?\s*\d)";
    private const string CatalogNumber = @"[A-Za-z]{0,3}\d+(?:[A-Za-z]{1,2}\d+)?[A-Za-z]?";

    private static readonly Regex NumberParts = new(@"^(?<prefix>.*?)(?<digits>\d+)(?<suffix>[A-Za-z]*)$",
        RegexOptions.CultureInvariant, MatchTimeout);

    private readonly Regex? _words;
    private readonly Regex? _excluded;
    private readonly Regex? _range;

    public GroupListingDetector(AppSettings settings)
    {
        var labels = new HashSet<string>(Clean(settings.GroupNumberedLabelWords), StringComparer.OrdinalIgnoreCase);
        _words = WordPattern(Clean(settings.GroupListingWords).Concat(Clean(settings.MultipleListingWords)), labels);
        _excluded = WordPattern(Clean(settings.ExcludedListingWords), new HashSet<string>());

        var separators = Clean(settings.ScottRangeSeparators)
            .OrderByDescending(s => s.Length)
            // A word separator ("to") needs spaces round it; a symbol ("-", "/") does not.
            .Select(s => s.All(char.IsLetter) ? @"\s+" + Regex.Escape(s) + @"\s+" : @"\s*" + Regex.Escape(s) + @"\s*")
            .ToList();
        if (separators.Count > 0)
            _range = new Regex(@"(?<![\p{L}\p{N}.$])(?<from>" + CatalogNumber + ")(?:" + string.Join("|", separators) + @")#?(?<to>" + CatalogNumber + @")(?![\p{L}\p{N}])",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeout);
    }

    /// <summary>
    /// True when the title contains one of the configured unwanted words (sheets, baseball cards...);
    /// such listings are not shown at all.
    /// </summary>
    public bool IsExcluded(string? title)
    {
        if (_excluded is null || string.IsNullOrWhiteSpace(title)) return false;
        try
        {
            return _excluded.IsMatch(title);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    private static Regex? WordPattern(IEnumerable<string> words, ISet<string> labels)
    {
        var alternatives = words
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(w => w.Length)
            .Select(w => string.Join(@"\s+", w.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape))
                         // The plural is never a label: "lots #65 #68" is still a group.
                         + (labels.Contains(w)
                             ? "(?:e?s" + NotInsideAWord + "|" + NotInsideAWord + NotANumberedLabel + ")"
                             : "(?:e?s)?" + NotInsideAWord))
            .ToList();
        return alternatives.Count == 0
            ? null
            : new Regex(NotAfterAWord + "(?:" + string.Join("|", alternatives) + ")",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeout);
    }

    public ListingKind Classify(string? title, string? wantedNumber)
    {
        if (string.IsNullOrWhiteSpace(title)) return ListingKind.Single;
        try
        {
            if (CoversWanted(title, wantedNumber)) return ListingKind.Range;
            return _words is not null && _words.IsMatch(title) ? ListingKind.Group : ListingKind.Single;
        }
        catch (RegexMatchTimeoutException)
        {
            return ListingKind.Single;   // an absurd title; leaving it unmarked is the harmless answer
        }
    }

    /// <summary>
    /// True when the title has "from-to" catalogue numbers with the wanted number at an end or in
    /// between. Tying it to the wanted number is what keeps years ("1963-1964") from counting.
    /// </summary>
    private bool CoversWanted(string title, string? wantedNumber)
    {
        if (_range is null || !TrySplit(wantedNumber, out var prefix, out var wanted)) return false;
        foreach (Match match in _range.Matches(title))
        {
            if (!TrySplit(match.Groups["from"].Value, out var fromPrefix, out var from)) continue;
            if (!TrySplit(match.Groups["to"].Value, out var toPrefix, out var to)) continue;
            if (!fromPrefix.Equals(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            // "C1-6" and "16T99-103" leave the prefix off the second number.
            if (toPrefix.Length > 0 && !toPrefix.Equals(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            if (from < to && from <= wanted && wanted <= to) return true;
        }
        return false;
    }

    /// <summary>"16T99" -> ("16T", 99); "C3a" -> ("C", 3); "65b" -> ("", 65).</summary>
    private static bool TrySplit(string? number, out string prefix, out long digits)
    {
        prefix = "";
        digits = 0;
        var match = NumberParts.Match((number ?? "").Trim());
        if (!match.Success) return false;
        prefix = match.Groups["prefix"].Value;
        return long.TryParse(match.Groups["digits"].Value, out digits);
    }

    private static IEnumerable<string> Clean(IEnumerable<string>? words) =>
        (words ?? Enumerable.Empty<string>()).Select(w => (w ?? "").Trim()).Where(w => w.Length > 0);
}
