using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>
/// Tells whether a listing title describes a group of stamps (a collection, an accumulation,
/// a lot of 20...) rather than one stamp, by looking for the configured words as whole words,
/// singular or plural. A word from the "numbered label" list directly followed by a number is
/// an auction label, not a group: "Lot 126 United States #65" is one stamp, "Lot of 12" is a group.
/// </summary>
public sealed class GroupListingDetector
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);
    private const string NotInsideAWord = @"(?![\p{L}\p{N}])";
    private const string NotAfterAWord = @"(?<![\p{L}\p{N}])";
    private const string NotANumberedLabel = @"(?!\s*(?:#|no\.?|number)?\s*\d)";

    private readonly Regex? _pattern;

    public GroupListingDetector(AppSettings settings)
    {
        var labels = new HashSet<string>(Clean(settings.GroupNumberedLabelWords), StringComparer.OrdinalIgnoreCase);
        var alternatives = Clean(settings.GroupListingWords)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(w => w.Length)
            .Select(w => string.Join(@"\s+", w.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape))
                         // The plural is never a label: "lots #65 #68" is still a group.
                         + (labels.Contains(w)
                             ? "(?:e?s" + NotInsideAWord + "|" + NotInsideAWord + NotANumberedLabel + ")"
                             : "(?:e?s)?" + NotInsideAWord))
            .ToList();
        if (alternatives.Count > 0)
            _pattern = new Regex(NotAfterAWord + "(?:" + string.Join("|", alternatives) + ")",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeout);
    }

    public bool IsGroup(string? title)
    {
        if (_pattern is null || string.IsNullOrWhiteSpace(title)) return false;
        try
        {
            return _pattern.IsMatch(title);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;   // an absurd title; leaving it unmarked is the harmless answer
        }
    }

    private static IEnumerable<string> Clean(IEnumerable<string>? words) =>
        (words ?? Enumerable.Empty<string>()).Select(w => (w ?? "").Trim()).Where(w => w.Length > 0);
}
