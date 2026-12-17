using System.Globalization;
using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>Reads the amount out of a price as a website shows it ("$1,250.00", "US $5.65"), for sorting.</summary>
public static class PriceText
{
    private const string EachFormat = "#,0.00#";   // cents, and a third decimal when a stamp costs less than a cent
    private static readonly Regex Amount = new(@"\d[\d,]*(?:\.\d+)?", RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);

    /// <summary>The first amount in the text, or null when it holds none.</summary>
    public static decimal? Value(string price)
    {
        var match = Amount.Match(price ?? "");
        return match.Success && decimal.TryParse(match.Value.Replace(",", ""), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }

    /// <summary>
    /// The price of one when the price buys that many: the same text with the amount divided
    /// ("$1.10" for 100 gives "$0.011"). Empty when the text holds no amount.
    /// </summary>
    public static string Each(string price, int quantity)
    {
        var match = Amount.Match(price ?? "");
        if (quantity < 1 || !match.Success || Value(price!) is not { } total) return "";
        return price![..match.Index] + (total / quantity).ToString(EachFormat, CultureInfo.InvariantCulture) + price[(match.Index + match.Length)..];
    }

    /// <summary>The amount <see cref="Each"/> shows, for sorting.</summary>
    public static decimal? EachValue(string price, int? quantity) =>
        quantity is >= 1 && Value(price) is { } total ? total / quantity.Value : null;
}
