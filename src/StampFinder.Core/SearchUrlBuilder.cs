namespace StampFinder.Core;

public static class SearchUrlBuilder
{
    public const string QueryToken = "{query}";
    public const string PageToken = "{page}";
    public const string CountryToken = "{country}";
    public const string NumberToken = "{number}";

    public static bool IsPaged(SiteConfig site) =>
        site.SearchUrlTemplate.Contains(PageToken, StringComparison.OrdinalIgnoreCase);

    public static string BuildQuery(string queryFormat, WantedStamp stamp) =>
        queryFormat
            .Replace(CountryToken, stamp.Country.Trim(), StringComparison.OrdinalIgnoreCase)
            .Replace(NumberToken, stamp.Number.Trim(), StringComparison.OrdinalIgnoreCase)
            .Trim();

    public static Uri Build(SiteConfig site, WantedStamp stamp, int page) =>
        Build(site.SearchUrlTemplate, site.QueryFormat, stamp, page);

    public static Uri Build(string urlTemplate, string queryFormat, WantedStamp stamp, int page = 1)
    {
        var query = Uri.EscapeDataString(BuildQuery(queryFormat, stamp));
        var url = urlTemplate
            .Replace(QueryToken, query, StringComparison.OrdinalIgnoreCase)
            .Replace(PageToken, page.ToString(), StringComparison.OrdinalIgnoreCase);
        return new Uri(url, UriKind.Absolute);
    }

    public static bool IsHttpUrl(string? text, out Uri uri)
    {
        if (Uri.TryCreate(text, UriKind.Absolute, out var parsed) &&
            (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps))
        {
            uri = parsed;
            return true;
        }
        uri = null!;
        return false;
    }
}
