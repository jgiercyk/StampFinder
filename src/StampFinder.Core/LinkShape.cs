using System.Text;
using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>
/// Generalises one link address into a pattern that matches its siblings:
/// /itm/123456 becomes ^/itm/\d+(?=[/?#]|$). Used by site research to spot listing links.
/// </summary>
public static class LinkShape
{
    private const int SlugMinLength = 12;
    private const string SegmentEnd = "(?=[/?#]|$)";

    /// <summary>Null when nothing in the address varies, i.e. it cannot be one of many listings.</summary>
    public static string? PatternFor(Uri uri)
    {
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var pattern = new StringBuilder("^");
        var variable = false;

        foreach (var segment in segments)
        {
            pattern.Append('/');
            if (segment.All(char.IsDigit))
            {
                pattern.Append(@"\d+");
                variable = true;
            }
            else if (LooksGenerated(segment))
            {
                pattern.Append("[^/?#]+");
                variable = true;
            }
            else
            {
                pattern.Append(Regex.Escape(segment));
            }
        }

        if (variable) return pattern.Append(SegmentEnd).ToString();

        // Fixed path: the listing is identified by a query parameter, e.g. /item.php?id=123.
        var idParameter = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2))
            .FirstOrDefault(p => p.Length == 2 && p[1].Any(char.IsDigit));
        if (idParameter is null || segments.Length == 0) return null;

        return pattern + @"/?\?(?:[^#]*&)?(?<id>" + Regex.Escape(idParameter[0]) + "=[^&#]+)";
    }

    private static bool LooksGenerated(string segment) =>
        segment.Any(char.IsDigit) ||
        (segment.Length >= SlugMinLength && (segment.Contains('-') || segment.Contains('_')));
}
