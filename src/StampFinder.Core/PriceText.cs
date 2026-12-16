using System.Globalization;
using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>Reads the amount out of a price as a website shows it ("$1,250.00", "US $5.65"), for sorting.</summary>
public static class PriceText
{
    private static readonly Regex Amount = new(@"\d[\d,]*(?:\.\d+)?", RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);

    /// <summary>The first amount in the text, or null when it holds none.</summary>
    public static decimal? Value(string price)
    {
        var match = Amount.Match(price ?? "");
        return match.Success && decimal.TryParse(match.Value.Replace(",", ""), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }
}
