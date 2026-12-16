namespace StampFinder.Core;

/// <summary>Application-wide settings. Defaults live here and nowhere else.</summary>
public sealed class AppSettings
{
    public string DefaultCountry { get; set; } = "US";
    public string DefaultQueryFormat { get; set; } = "{country} Scott {number}";
    public string ResearchSampleNumber { get; set; } = "65";
    public string UserAgent { get; set; } = "Mozilla/5.0 (compatible; StampFinder/1.0)";
    public int RequestTimeoutSeconds { get; set; } = 30;
    public int DelayBetweenRequestsMs { get; set; } = 2000;
    public int MaxResponseBytes { get; set; } = 5_000_000;
    public int MaxFailuresPerSite { get; set; } = 2;
    public int MaxLogLines { get; set; } = 500;
    public int MaxLogFileBytes { get; set; } = 1_000_000;
    public string NewResultColor { get; set; } = "#FFF2A8";

    /// <summary>Highlight for listings that are a mix of stamps (a collection, a lot, a set...) rather than the one stamp.</summary>
    public string GroupResultColor { get; set; } = "#FF9E9E";

    /// <summary>Title words (singular; plurals match too) that mean a group of stamps.</summary>
    public List<string> GroupListingWords { get; set; } = new()
    {
        "collection", "accumulation", "batch", "lot", "group", "mixture", "mix", "mixed", "assortment",
        "assorted", "hoard", "bundle", "bulk", "wholesale", "dealer stock", "stockbook", "stock book",
        "stockpage", "stock page", "album", "selection", "duplicate", "estate", "holding", "remainder",
        "box", "binder", "glassine", "packet", "kiloware", "set",
    };

    /// <summary>Title words (singular; plurals match too) that mean several copies of one stamp.</summary>
    public List<string> MultipleListingWords { get; set; } = new()
    {
        "pair", "block", "strip", "pane", "multiple", "booklet", "coil roll", "roll",
    };

    /// <summary>Title words (singular; plurals match too) for listings that are not wanted and are never shown.</summary>
    public List<string> ExcludedListingWords { get; set; } = new()
    {
        "sheet", "sheetlet", "baseball", "topps", "bowman", "panini", "donruss", "fleer", "upper deck",
        "trading card", "rookie",
    };

    /// <summary>What joins the two numbers of a catalogue-number range in a title ("1230-1260", "1242/1260").</summary>
    public List<string> ScottRangeSeparators { get; set; } = new() { "-", "\u2013", "\u2014", "/", "to", "thru", "through" };

    /// <summary>Of those words, the ones that are only a label when a number follows ("Lot 126").</summary>
    public List<string> GroupNumberedLabelWords { get; set; } = new() { "lot" };

    /// <summary>How long the built-in browser lets a page's scripts run before the page is read.</summary>
    public int BrowserSettleMs { get; set; } = 2500;

    /// <summary>How long the built-in browser waits for a bot-check page to clear by itself.</summary>
    public int BrowserChallengeWaitSeconds { get; set; } = 15;

    public string EbayTokenUrl { get; set; } = "https://api.ebay.com/identity/v1/oauth2/token";
    public string EbaySearchUrl { get; set; } = "https://api.ebay.com/buy/browse/v1/item_summary/search";
    public string EbayScope { get; set; } = "https://api.ebay.com/oauth/api_scope";
    public string EbayDefaultMarketplaceId { get; set; } = "EBAY_US";
    public int EbayPageSize { get; set; } = 200;

    /// <summary>Dealer catalogue searched for a stamp's picture; its results show "number - description" pictures.</summary>
    public string CatalogPictureSiteName { get; set; } = "mysticstamp.com";
    public string CatalogPictureSearchUrlTemplate { get; set; } = "https://www.mysticstamp.com/shop/?search_query={query}";
    public string CatalogPictureQueryFormat { get; set; } = "{number}";

    /// <summary>Countries (as typed on the want list) the catalogue covers; others go straight to the image search.</summary>
    public List<string> CatalogPictureCountries { get; set; } = new() { "US", "USA", "United States" };

    /// <summary>Image search used when the catalogue has no picture; {query} is replaced by the search words.</summary>
    public string StampPictureUrlTemplate { get; set; } = "https://www.bing.com/images/search?q={query}";
    public string StampPictureQueryFormat { get; set; } = "{country} Scott {number} stamp";
}

/// <summary>How StampFinder reads a website.</summary>
public enum AccessMode
{
    /// <summary>Plain web request; fastest, but many sites refuse it.</summary>
    Http,

    /// <summary>Pages are loaded in the built-in browser (WebView2), scripts included.</summary>
    Browser,

    /// <summary>eBay's official Browse API, using the owner's developer keys.</summary>
    EbayApi,
}

public sealed class WantedStamp
{
    public string Country { get; set; } = "";
    public string Number { get; set; } = "";
    public string Notes { get; set; } = "";

    /// <summary>False leaves the stamp on the list but out of searches; its saved listings stay as they were.</summary>
    public bool Include { get; set; } = true;

    /// <summary>Catalogue picture found for this stamp, remembered so it is looked up only once.</summary>
    public string PictureTitle { get; set; } = "";
    public string PictureImageUrl { get; set; } = "";
    public string PicturePageUrl { get; set; } = "";

    public string Key => (Country.Trim() + " " + Number.Trim()).Trim().ToUpperInvariant();
}

public sealed class SiteConfig
{
    public string Name { get; set; } = "";
    public string HomeUrl { get; set; } = "";
    public AccessMode Access { get; set; } = AccessMode.Http;

    /// <summary>eBay API only: which eBay marketplace to search, e.g. EBAY_US.</summary>
    public string EbayMarketplaceId { get; set; } = "";

    /// <summary>eBay API only: optional category ID that narrows the search.</summary>
    public string EbayCategoryId { get; set; } = "";

    /// <summary>Absolute URL containing {query}, and optionally {page} for paged results.</summary>
    public string SearchUrlTemplate { get; set; } = "";

    /// <summary>Search words sent to the site; {country} and {number} are replaced.</summary>
    public string QueryFormat { get; set; } = "";

    /// <summary>Regex matched against a link's path and query; a match marks the link as a listing.</summary>
    public string ItemLinkPattern { get; set; } = "";

    public int MaxPages { get; set; } = 1;
    public bool RequireNumberInTitle { get; set; } = true;
    public bool Enabled { get; set; }
    public string Notes { get; set; } = "";

    public bool IsSearchable => Access == AccessMode.EbayApi
        ? !string.IsNullOrWhiteSpace(EbayMarketplaceId)
        : !string.IsNullOrWhiteSpace(SearchUrlTemplate) && !string.IsNullOrWhiteSpace(ItemLinkPattern);

    public SiteConfig Clone() => (SiteConfig)MemberwiseClone();
}

public sealed class AppConfig
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public AppSettings Settings { get; set; } = new();
    public List<WantedStamp> Wanted { get; set; } = new();
    public List<SiteConfig> Sites { get; set; } = new();
}

/// <summary>One listing currently offered on a site for one wanted stamp.</summary>
public sealed class Listing
{
    public string Site { get; set; } = "";
    public string WantedKey { get; set; } = "";
    public string ItemKey { get; set; } = "";
    public string Title { get; set; } = "";
    public string Price { get; set; } = "";

    /// <summary>Address of the listing's own page on the website. Every stored listing has one.</summary>
    public string Url { get; set; } = "";
    public DateTime FirstSeenUtc { get; set; }
    public DateTime LastSeenUtc { get; set; }

    /// <summary>True when the listing first appeared in the most recent search.</summary>
    public bool IsNew { get; set; }
}

public sealed class SiteStatus
{
    public DateTime LastSearchUtc { get; set; }
    public bool Ok { get; set; }
    public string Message { get; set; } = "";
}

public sealed class ResultsFile
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public DateTime? LastSearchUtc { get; set; }
    public List<Listing> Listings { get; set; } = new();
    public Dictionary<string, SiteStatus> SiteStatus { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
