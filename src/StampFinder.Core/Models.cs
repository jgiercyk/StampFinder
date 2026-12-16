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
}

public sealed class WantedStamp
{
    public string Country { get; set; } = "";
    public string Number { get; set; } = "";
    public string Notes { get; set; } = "";

    public string Key => (Country.Trim() + " " + Number.Trim()).Trim().ToUpperInvariant();
}

public sealed class SiteConfig
{
    public string Name { get; set; } = "";
    public string HomeUrl { get; set; } = "";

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

    public bool IsSearchable =>
        !string.IsNullOrWhiteSpace(SearchUrlTemplate) && !string.IsNullOrWhiteSpace(ItemLinkPattern);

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
