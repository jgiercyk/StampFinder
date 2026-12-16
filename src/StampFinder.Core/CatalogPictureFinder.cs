using AngleSharp.Dom;

namespace StampFinder.Core;

public sealed record StampPicture(string Title, string ImageUrl, string PageUrl);

/// <summary>
/// Finds one stamp's picture on a dealer catalogue's search results page. It relies on the
/// convention Mystic Stamp Company uses: every product picture is captioned
/// "&lt;Scott number&gt; - &lt;description&gt;", so the picture whose caption starts with exactly the
/// wanted number is that stamp ("65 - ..." but not "65b - ..." or "765 - ...").
/// </summary>
public static class CatalogPictureFinder
{
    private const string CaptionSeparator = " - ";
    private const string PlaceholderMarker = "coming-soon";
    private const int MaxAncestorsToLink = 6;

    public static bool Covers(AppSettings settings, WantedStamp stamp) =>
        settings.CatalogPictureCountries.Any(c => string.Equals(c.Trim(), stamp.Country.Trim(), StringComparison.OrdinalIgnoreCase));

    public static StampPicture? Find(string html, Uri pageUri, string number)
    {
        var prefix = number.Trim() + CaptionSeparator;
        foreach (var image in ListingExtractor.Parse(html).QuerySelectorAll("img[alt]"))
        {
            var caption = (image.GetAttribute("alt") ?? "").Trim();
            if (!caption.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;

            var source = image.GetAttribute("src");
            if (string.IsNullOrWhiteSpace(source) || source.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                source = image.GetAttribute("data-src");
            if (!ListingExtractor.TryResolve(pageUri, source, out var imageUri)) continue;
            if (imageUri.AbsoluteUri.Contains(PlaceholderMarker, StringComparison.OrdinalIgnoreCase)) continue;

            return new StampPicture(caption, imageUri.AbsoluteUri, ProductPageFor(image, pageUri));
        }
        return null;
    }

    /// <summary>The product link around or beside the picture; the search page itself when none is found.</summary>
    private static string ProductPageFor(IElement image, Uri pageUri)
    {
        var element = image;
        for (var depth = 0; element is not null && depth < MaxAncestorsToLink; depth++, element = element.ParentElement)
        {
            var link = element.TagName.Equals("A", StringComparison.OrdinalIgnoreCase) ? element : element.QuerySelector("a[href]");
            if (link is not null && ListingExtractor.TryResolve(pageUri, link.GetAttribute("href"), out var uri)) return uri.AbsoluteUri;
        }
        return pageUri.AbsoluteUri;
    }
}
