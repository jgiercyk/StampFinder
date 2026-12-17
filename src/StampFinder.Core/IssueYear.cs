using System.Globalization;
using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>
/// Tells whether a listing can be the wanted stamp by its year of issue. A wanted stamp's notes
/// usually give the year ("1993 Maldives", "Belgium 1961. Animals"), and so do most titles; a
/// title that names the right country and number but only other years is another stamp
/// (Maldives 186 of 1966 is not Maldives 186A of 1993). Says yes whenever either side gives no year.
/// </summary>
public static class IssueYear
{
    // A year standing on its own: not marked as a catalogue number ("Scott 1987", "#1987"), not a
    // price or part of a longer token, not an end of a run of numbers ("1983-1987", "2010-23"),
    // and not the year of a catalogue's values ("2026 SCV = $2.25").
    private static readonly Regex Year = new(
        @"(?<![A-Za-z0-9$#])(?<!\d[.,])(?<!(?:scott|sc\.?|no\.)\s*#?\s*)(?<!\d[A-Za-z]?\s*[-\u2013/&]\s*#?)(\d{4})(?![A-Za-z0-9])(?![.,]\d)(?!\s*[-\u2013/&]\s*#?\d)(?!\s*(?:scv|cv|scott|cat\b|catalog))",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);

    public static IReadOnlyList<int> YearsIn(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return Array.Empty<int>();
        try
        {
            return Year.Matches(text).Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture))
                .Where(y => y is >= ScottNumber.FirstYearOfIssue and <= ScottNumber.LastYearOfIssue).Distinct().ToList();
        }
        catch (RegexMatchTimeoutException)
        {
            return Array.Empty<int>();
        }
    }

    /// <summary>False only when the notes and the title both give years and none of them agree within the tolerance.</summary>
    public static bool Fits(string? title, WantedStamp stamp, AppSettings settings)
    {
        var wanted = YearsIn(stamp.Notes);
        if (wanted.Count == 0) return true;
        var named = YearsIn(title);
        return named.Count == 0 || named.Any(n => wanted.Any(w => Math.Abs(n - w) <= settings.IssueYearTolerance));
    }
}
