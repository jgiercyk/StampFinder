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

    /// <summary>
    /// True when the text mentions the number as a whole token: "65" matches "Scott #65"
    /// but not "1865", "65a", "$65", "65.00" or an auction's "Lot 65".
    /// </summary>
    public static bool IsMentionedIn(string? text, string number)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrWhiteSpace(number)) return false;
        var pattern = @"(?<![A-Za-z0-9$])(?<!\d[.,])(?<!\blot\s*#?\s*)" + Regex.Escape(number.Trim()) + @"(?![A-Za-z0-9])(?![.,]\d)";
        return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
