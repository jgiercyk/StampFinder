using System.Text.RegularExpressions;

namespace StampFinder.Core;

public static class ScottNumber
{
    public const int MaxLength = 15;

    // Scott numbers carry letter prefixes and suffixes (C3a, RW1, 10X1, 65-E15h), so the
    // shape check is deliberately loose: short, alphanumeric, at least one digit.
    private static readonly Regex Shape = new(@"^[A-Za-z0-9][A-Za-z0-9\-\.]*$", RegexOptions.CultureInvariant);

    public static bool IsValid(string? number)
    {
        if (string.IsNullOrWhiteSpace(number)) return false;
        var n = number.Trim();
        return n.Length <= MaxLength && Shape.IsMatch(n) && n.Any(char.IsDigit);
    }

    /// <summary>Stamps began in 1840; a bare number from then to this year reads as a year of issue in a title.</summary>
    public const int FirstYearOfIssue = 1840;
    public const int LastYearOfIssue = 2099;

    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(2);

    // Not part of a longer token, a price or a decimal, an auction's "Lot 65", or a count ("set of 6", "4 x 2").
    private const string NotBefore = @"(?<![A-Za-z0-9$])(?<!\d[.,])(?<!\blot\s*#?\s*)(?<!\b(?:of|x)\s+)";
    // Not part of a longer token or a decimal, and not counting something ("6 stamps", "2 values"; "370 stamp" names one).
    private const string NotAfter = @"(?![A-Za-z0-9])(?![.,]\d)(?!\s+(?:stamps|values|pieces|pcs|different)\b)";
    // "Scott", "Sc", "#" or "No." and any run of plain numbers it introduces ("Scott 1983-1987", "#2706, 2707");
    // another kind of number in between ("#1998-1999, J115, 1985") ends the run, and what follows is a year.
    private const string CatalogueMarkerBefore = @"(?<=(?<![A-Za-z])(?:scott|sc\.?|#|no\.)\s*#?\s*(?:\d+[A-Za-z]?\s*(?:[-\u2013,/&]|and|to)\s*#?\s*)*)";

    /// <summary>
    /// True when the text mentions the number as a whole token: "65" matches "Scott #65"
    /// but not "1865", "65a", "$65", "65.00", an auction's "Lot 65" or "set of 65".
    /// A number that reads as a year ("1984") only counts when the title marks it as a
    /// catalogue number ("Scott 1984", "#1984"): most titles give the year of issue.
    /// </summary>
    public static bool IsMentionedIn(string? text, string number)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrWhiteSpace(number)) return false;
        var wanted = number.Trim();
        var pattern = NotBefore + (LooksLikeAYear(wanted) ? CatalogueMarkerBefore : "") + Regex.Escape(wanted) + NotAfter;
        return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeout);
    }

    /// <summary>
    /// The set a lettered number belongs to ("4546g" gives "4546"); null when the number is not
    /// a set member or sets are not searched for.
    /// </summary>
    public static string? SetOf(string? number, AppSettings settings)
    {
        if (!settings.SearchSetOfLetteredNumber || string.IsNullOrWhiteSpace(number)) return null;
        var match = Regex.Match(number.Trim(), settings.SetMemberPattern, RegexOptions.CultureInvariant, MatchTimeout);
        return match.Success && match.Groups[1].Value.Length > 0 ? match.Groups[1].Value : null;
    }

    /// <summary>True when the text names the set a lettered number belongs to, and not the number itself.</summary>
    public static bool NamesOnlyTheSetOf(string? text, string? number, AppSettings settings) =>
        SetOf(number, settings) is { } set && !IsMentionedIn(text, number!) && IsMentionedIn(text, set);

    public static bool LooksLikeAYear(string number) =>
        number.Length == 4 && number.All(char.IsDigit)
        && int.Parse(number, System.Globalization.CultureInfo.InvariantCulture) is >= FirstYearOfIssue and <= LastYearOfIssue;
}
