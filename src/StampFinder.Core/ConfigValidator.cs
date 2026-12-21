using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>The single place that decides whether configuration values are acceptable.</summary>
public static class ConfigValidator
{
    public static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);
    private static readonly Regex PageVariable = new(@"^[A-Za-z_$][A-Za-z0-9_$]*$", RegexOptions.CultureInvariant, RegexTimeout);
    public const int MaxPagesLimit = 20;

    public const int EbayMaxPageSize = 200;

    private static readonly Regex HtmlColor = new("^#[0-9A-Fa-f]{6}$", RegexOptions.CultureInvariant);
    private const int HipStampMaxPageSize = 100;   // the service's own limit
    private static readonly Regex HeaderName = new("^[A-Za-z0-9-]{1,60}$", RegexOptions.CultureInvariant);
    private static readonly Regex EbayMarketplace = new("^EBAY_[A-Z]{2,10}$", RegexOptions.CultureInvariant);
    private static readonly Regex EbayCategory = new(@"^\d{0,12}$", RegexOptions.CultureInvariant);

    public static Regex CompileItemPattern(string pattern) =>
        new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    private const int MaxListNameLength = 120;

    public static List<string> Validate(AppConfig config)
    {
        var errors = new List<string>();
        errors.AddRange(ValidateSettings(config.Settings));

        var wantedKeys = new HashSet<string>();
        foreach (var stamp in config.Wanted)
        {
            errors.AddRange(ValidateWanted(stamp));
            if (!wantedKeys.Add(stamp.Key)) errors.Add($"Wanted stamp '{stamp.Key}' is listed more than once.");
        }

        var listNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var list in config.Checklists)
        {
            if (string.IsNullOrWhiteSpace(list.Name) || list.Name.Length > MaxListNameLength) errors.Add($"A checklist's name must be 1-{MaxListNameLength} characters.");
            if (!listNames.Add(list.Name.Trim())) errors.Add($"Checklist '{list.Name}' is listed more than once.");
            var keys = new HashSet<string>();
            foreach (var stamp in list.Stamps)
            {
                errors.AddRange(ValidateWanted(stamp));
                if (!keys.Add(stamp.Key)) errors.Add($"'{stamp.Key}' is in checklist '{list.Name}' more than once.");
            }
        }
        if (config.ActiveList.Length > 0 && config.ActiveChecklist is null) errors.Add($"The list in use, '{config.ActiveList}', does not exist.");

        var siteNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var site in config.Sites)
        {
            errors.AddRange(ValidateSite(site));
            if (!siteNames.Add(site.Name.Trim())) errors.Add($"Website '{site.Name}' is listed more than once.");
        }
        return errors;
    }

    private static bool IsPattern(string? pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern)) return false;
        try
        {
            _ = new Regex(pattern, RegexOptions.None, RegexTimeout);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public static List<string> ValidateSettings(AppSettings s)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(s.UserAgent)) errors.Add("Settings.UserAgent must not be empty.");
        if (s.RequestTimeoutSeconds is < 1 or > 300) errors.Add("Settings.RequestTimeoutSeconds must be 1-300.");
        if (s.DelayBetweenRequestsMs is < 0 or > 600_000) errors.Add("Settings.DelayBetweenRequestsMs must be 0-600000.");
        if (s.ApiParallelRequests is < 1 or > 16) errors.Add("Settings.ApiParallelRequests must be 1-16.");
        if (s.ApiDelayBetweenRequestsMs is < 0 or > 600_000) errors.Add("Settings.ApiDelayBetweenRequestsMs must be 0-600000.");
        if (s.SearchFreshHours is < 0 or > 8760) errors.Add("Settings.SearchFreshHours must be 0-8760.");
        if (s.SearchSaveEverySeconds is < 5 or > 86_400) errors.Add("Settings.SearchSaveEverySeconds must be 5-86400.");
        if (s.RateLimitPauseSeconds is < 1 or > 86_400) errors.Add("Settings.RateLimitPauseSeconds must be 1-86400.");
        if (s.RateLimitMaxPauses is < 0 or > 100) errors.Add("Settings.RateLimitMaxPauses must be 0-100.");
        if (s.MaxResponseBytes < 10_000) errors.Add("Settings.MaxResponseBytes must be at least 10000.");
        if (s.MaxFailuresPerSite < 1) errors.Add("Settings.MaxFailuresPerSite must be at least 1.");
        if (s.MaxLogLines < 10) errors.Add("Settings.MaxLogLines must be at least 10.");
        if (s.MaxLogFileBytes < 10_000) errors.Add("Settings.MaxLogFileBytes must be at least 10000.");
        if (!HtmlColor.IsMatch(s.NewResultColor ?? "")) errors.Add("Settings.NewResultColor must look like #RRGGBB.");
        if (!HtmlColor.IsMatch(s.GroupResultColor ?? "")) errors.Add("Settings.GroupResultColor must look like #RRGGBB.");
        if (s.GroupListingWords is null) errors.Add("Settings.GroupListingWords must be a list (it may be empty).");
        if (!SearchUrlBuilder.IsHttpUrl(s.EbayDeveloperSiteUrl ?? "", out _)) errors.Add("Settings.EbayDeveloperSiteUrl must be a web address.");
        if (!SearchUrlBuilder.IsHttpUrl(s.EbayKeysPageUrl ?? "", out _)) errors.Add("Settings.EbayKeysPageUrl must be a web address.");
        if (string.IsNullOrEmpty(s.CatalogPictureCaptionSeparator)) errors.Add("Settings.CatalogPictureCaptionSeparator must not be empty.");
        if (s.CatalogPicturePlaceholderMarkers is null) errors.Add("Settings.CatalogPicturePlaceholderMarkers must be a list (it may be empty).");
        if (s.PageDataRoots is null || s.PageDataRoots.Any(r => !PageVariable.IsMatch(r ?? ""))) errors.Add("Settings.PageDataRoots must be a list of plain variable names such as __NUXT__.");
        if (!SearchUrlBuilder.IsHttpUrl(s.TopicIndexUrl ?? "", out _)) errors.Add("Settings.TopicIndexUrl must be a web address.");
        if (!(s.TopicSearchUrlTemplate ?? "").Contains("{query}") || !SearchUrlBuilder.IsHttpUrl(s.TopicSearchUrlTemplate!.Replace("{query}", "x").Replace("{page}", "1"), out _))
            errors.Add("Settings.TopicSearchUrlTemplate must be a web address containing {query}.");
        if (!IsPattern(s.TopicNumberPattern)) errors.Add("Settings.TopicNumberPattern must be a valid pattern.");
        if (!IsPattern(s.TitleScottNumberPattern)) errors.Add("Settings.TitleScottNumberPattern must be a valid pattern.");
        if (!IsPattern(s.TitleForeignScottNumberPattern)) errors.Add("Settings.TitleForeignScottNumberPattern must be a valid pattern.");
        if (s.QuantityMinimum < 2 || s.QuantityMaximum < s.QuantityMinimum) errors.Add("Settings.QuantityMinimum must be at least 2 and QuantityMaximum no smaller than it.");
        if (s.QuantityUnitWords is null || s.QuantityPackWords is null || s.MixedLotWords is null) errors.Add("Settings.QuantityUnitWords, QuantityPackWords and MixedLotWords must be lists.");
        if (!IsPattern(s.TitleTelegraphNumberPattern)) errors.Add("Settings.TitleTelegraphNumberPattern must be a valid pattern.");
        if (s.TopicSuggestionSkipWords is null || s.CatalogCountryPrefixes is null) errors.Add("Settings.TopicSuggestionSkipWords must be a list and CatalogCountryPrefixes a table.");
        if (s.CountryOtherNames is null || s.CountryOtherNames.Values.Any(v => v is null)) errors.Add("Settings.CountryOtherNames must be a table of lists.");
        if (s.IssueYearTolerance is < 0 or > 50 || s.CountryNamesThatDecide is null) errors.Add("Settings.IssueYearTolerance must be 0-50 and CountryNamesThatDecide must be a list.");
        if (!IsPattern(s.CatalogForeignCaptionPattern)) errors.Add("Settings.CatalogForeignCaptionPattern must be a valid pattern.");
        if (s.EbayKeywordCategoryIds is null || s.EbayKeywordCategoryIds.Count == 0 || s.EbayKeywordCategoryIds.Any(string.IsNullOrWhiteSpace) || s.EbayKeywordMaxPages is < 1 or > 50 || s.EbayKeywordMinSellers < 1 || s.TopicCountryNames is null || s.TitleOtherCatalogWords is null)
            errors.Add("Settings.EbayKeywordCategoryIds must list at least one category, EbayKeywordMaxPages must be 1-50, EbayKeywordMinSellers at least 1, and TopicCountryNames and TitleOtherCatalogWords must be lists.");
        if (s.EbayTopicMaxPages is < 1 or > 50 || s.EbayTopicMinSellers < 1) errors.Add("Settings.EbayTopicMaxPages must be 1-50 and EbayTopicMinSellers at least 1.");
        if (string.IsNullOrWhiteSpace(s.EbayTopicCategoryId) || string.IsNullOrWhiteSpace(s.EbayTopicAspectName) || s.EbayTopicIgnoredValues is null)
            errors.Add("Settings.EbayTopicCategoryId and EbayTopicAspectName must not be empty and EbayTopicIgnoredValues must be a list.");
        if (new[] { s.ChecklistColumnCountry, s.ChecklistColumnNumber }.Any(string.IsNullOrWhiteSpace) || s.HomeCountryNames is null)
            errors.Add("Settings.ChecklistColumnCountry and ChecklistColumnNumber must not be empty and HomeCountryNames must be a list.");
        if (s.TopicMaxPagesPerKeyword is < 1 or > 50) errors.Add("Settings.TopicMaxPagesPerKeyword must be 1-50.");
        if (!new[] { "{topic}", "{page}", "{size}" }.All(p => (s.CatalogTopicApiUrlTemplate ?? "").Contains(p, StringComparison.Ordinal))
            || !SearchUrlBuilder.IsHttpUrl(s.CatalogTopicApiUrlTemplate!.Replace("{topic}", "x").Replace("{page}", "1").Replace("{size}", "1"), out _))
            errors.Add("Settings.CatalogTopicApiUrlTemplate must be an http(s) address containing {topic}, {page} and {size}.");
        if (!SearchUrlBuilder.IsHttpUrl(s.CatalogTopicSiteUrl, out _)) errors.Add("Settings.CatalogTopicSiteUrl must be an http(s) address.");
        if (string.IsNullOrWhiteSpace(s.CatalogTopicFacetField) || string.IsNullOrEmpty(s.CatalogTopicSeparator) || !(s.CatalogTopicListNameFormat ?? "").Contains("{topic}", StringComparison.Ordinal))
            errors.Add("Settings.CatalogTopicFacetField and CatalogTopicSeparator must not be empty and CatalogTopicListNameFormat must contain {topic}.");
        if (s.CatalogTopicRoots is null || s.CatalogTopicRoots.Count == 0 || s.CatalogTopicRoots.Any(string.IsNullOrWhiteSpace)) errors.Add("Settings.CatalogTopicRoots must list at least one category.");
        if (string.IsNullOrWhiteSpace(s.NoListingsText)) errors.Add("Settings.NoListingsText must not be empty.");
        if (s.CatalogTopicPageSize is < 1 or > 500) errors.Add("Settings.CatalogTopicPageSize must be 1-500.");
        if (s.CatalogTopicMaxPages is < 1 or > 1000) errors.Add("Settings.CatalogTopicMaxPages must be 1-1000.");
        if (s.CatalogTopicDelayMs is < 0 or > 600_000 || s.CatalogTopicCheckDelayMs is < 0 or > 600_000) errors.Add("Settings.CatalogTopicDelayMs and CatalogTopicCheckDelayMs must be 0-600000.");
        if (s.CatalogTopicMaxSetSize is < 2 or > 500) errors.Add("Settings.CatalogTopicMaxSetSize must be 2-500.");
        if (!IsPattern(s.CatalogTopicNumberPattern) || !IsPattern(s.CatalogTopicSetPattern)) errors.Add("Settings.CatalogTopicNumberPattern and CatalogTopicSetPattern must be valid patterns.");
        if (s.CatalogTopicHouseNumberPrefixes is null || s.CatalogTopicSkipCountries is null) errors.Add("Settings.CatalogTopicHouseNumberPrefixes and CatalogTopicSkipCountries must be lists.");
        if (string.IsNullOrWhiteSpace(s.TopicIndexNameSelector) || s.TopicFillerWords is null || s.TopicHouseNumberPrefixes is null) errors.Add("Settings.TopicIndexNameSelector must not be empty; TopicFillerWords and TopicHouseNumberPrefixes must be lists.");
        if (s.ListedThisWeekDays < 1 || s.ListedThisMonthDays < 1) errors.Add("Settings.ListedThisWeekDays and ListedThisMonthDays must be at least 1.");
        if (s.MaxScottRangeSpan < 1) errors.Add("Settings.MaxScottRangeSpan must be at least 1.");
        if (s.ExcludedListingWords is null) errors.Add("Settings.ExcludedListingWords must be a list (it may be empty).");
        if (s.MultipleListingWords is null) errors.Add("Settings.MultipleListingWords must be a list (it may be empty).");
        if (s.ScottRangeSeparators is null) errors.Add("Settings.ScottRangeSeparators must be a list (it may be empty).");
        if (s.GroupNumberedLabelWords is null) errors.Add("Settings.GroupNumberedLabelWords must be a list (it may be empty).");
        if (!ScottNumber.IsValid(s.ResearchSampleNumber)) errors.Add("Settings.ResearchSampleNumber is not a valid Scott number.");
        if (string.IsNullOrWhiteSpace(s.DefaultQueryFormat) ||
            !s.DefaultQueryFormat.Contains(SearchUrlBuilder.NumberToken, StringComparison.OrdinalIgnoreCase))
            errors.Add("Settings.DefaultQueryFormat must contain {number}.");
        if (s.BrowserSettleMs is < 0 or > 60_000) errors.Add("Settings.BrowserSettleMs must be 0-60000.");
        if (s.BrowserChallengeWaitSeconds is < 0 or > 120) errors.Add("Settings.BrowserChallengeWaitSeconds must be 0-120.");
        if (!SearchUrlBuilder.IsHttpUrl(s.EbayTokenUrl, out _)) errors.Add("Settings.EbayTokenUrl must be a web address.");
        if (!SearchUrlBuilder.IsHttpUrl(s.EbaySearchUrl, out _)) errors.Add("Settings.EbaySearchUrl must be a web address.");
        if (string.IsNullOrWhiteSpace(s.EbayScope)) errors.Add("Settings.EbayScope must not be empty.");
        if (!EbayMarketplace.IsMatch(s.EbayDefaultMarketplaceId ?? "")) errors.Add("Settings.EbayDefaultMarketplaceId must look like EBAY_US.");
        if (!(s.StampPictureUrlTemplate ?? "").Contains(SearchUrlBuilder.QueryToken, StringComparison.OrdinalIgnoreCase) ||
            !SearchUrlBuilder.IsHttpUrl((s.StampPictureUrlTemplate ?? "").Replace(SearchUrlBuilder.QueryToken, "x", StringComparison.OrdinalIgnoreCase), out _))
            errors.Add("Settings.StampPictureUrlTemplate must be a web address containing {query}.");
        if (!(s.CatalogPictureSearchUrlTemplate ?? "").Contains(SearchUrlBuilder.QueryToken, StringComparison.OrdinalIgnoreCase) ||
            !SearchUrlBuilder.IsHttpUrl((s.CatalogPictureSearchUrlTemplate ?? "").Replace(SearchUrlBuilder.QueryToken, "x", StringComparison.OrdinalIgnoreCase), out _))
            errors.Add("Settings.CatalogPictureSearchUrlTemplate must be a web address containing {query}.");
        if (!(s.CatalogPictureQueryFormat ?? "").Contains(SearchUrlBuilder.NumberToken, StringComparison.OrdinalIgnoreCase))
            errors.Add("Settings.CatalogPictureQueryFormat must contain {number}.");
        if (string.IsNullOrWhiteSpace(s.CatalogPictureSiteName)) errors.Add("Settings.CatalogPictureSiteName must not be empty.");
        if (s.CatalogPictureCountries is null) errors.Add("Settings.CatalogPictureCountries must be a list (it may be empty).");
        if (!(s.StampPictureQueryFormat ?? "").Contains(SearchUrlBuilder.NumberToken, StringComparison.OrdinalIgnoreCase))
            errors.Add("Settings.StampPictureQueryFormat must contain {number}.");
        if (s.EbayPageSize is < 1 or > EbayMaxPageSize) errors.Add($"Settings.EbayPageSize must be 1-{EbayMaxPageSize}.");
        if (!Uri.TryCreate(s.HipStampSearchUrl, UriKind.Absolute, out var hipStamp) || hipStamp.Scheme != Uri.UriSchemeHttps || hipStamp.Query.Length > 0)
            errors.Add("Settings.HipStampSearchUrl must be an https:// address without a query.");   // the key must never travel unencrypted
        if (!HeaderName.IsMatch(s.HipStampKeyHeader ?? "")) errors.Add("Settings.HipStampKeyHeader must be a header name (letters, digits and '-').");
        if (s.HipStampHosts is null || s.HipStampHosts.Any(string.IsNullOrWhiteSpace)) errors.Add("Settings.HipStampHosts must be a list of host names (it may be empty).");
        if (s.HipStampPageSize is < 1 or > HipStampMaxPageSize) errors.Add($"Settings.HipStampPageSize must be 1-{HipStampMaxPageSize}.");
        if (s.HipStampParallelRequests is < 1 or > 8) errors.Add("Settings.HipStampParallelRequests must be 1-8.");
        if (s.HipStampDelayBetweenRequestsMs is < 0 or > 60000) errors.Add("Settings.HipStampDelayBetweenRequestsMs must be 0-60000.");
        try { TimeZoneInfo.FindSystemTimeZoneById(s.HipStampTimeZoneId ?? ""); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException)
        { errors.Add("Settings.HipStampTimeZoneId must be a time zone this PC knows, e.g. Eastern Standard Time."); }
        if (string.IsNullOrWhiteSpace(s.HipStampDollarCurrency)) errors.Add("Settings.HipStampDollarCurrency must not be empty.");
        return errors;
    }

    public static List<string> ValidateWanted(WantedStamp stamp)
    {
        var errors = new List<string>();
        if (!ScottNumber.IsValid(stamp.Number))
            errors.Add($"'{stamp.Number}' is not a valid Scott number (letters, digits, '-' or '.', at least one digit, up to {ScottNumber.MaxLength} characters).");
        if (stamp.Country.Trim().Length > 40) errors.Add("Country must be 40 characters or fewer.");
        return errors;
    }

    /// <summary>A site may be saved half-configured, but it can only be enabled when it is searchable.</summary>
    public static List<string> ValidateSite(SiteConfig site)
    {
        var errors = new List<string>();
        var label = string.IsNullOrWhiteSpace(site.Name) ? "(unnamed website)" : site.Name;

        if (string.IsNullOrWhiteSpace(site.Name)) errors.Add("Website name must not be empty.");
        if (site.MaxPages is < 1 or > MaxPagesLimit) errors.Add($"{label}: Max pages must be 1-{MaxPagesLimit}.");

        if (!string.IsNullOrWhiteSpace(site.SearchUrlTemplate))
        {
            if (!site.SearchUrlTemplate.Contains(SearchUrlBuilder.QueryToken, StringComparison.OrdinalIgnoreCase))
                errors.Add($"{label}: Search URL template must contain {{query}}.");
            var probe = site.SearchUrlTemplate
                .Replace(SearchUrlBuilder.QueryToken, "x", StringComparison.OrdinalIgnoreCase)
                .Replace(SearchUrlBuilder.PageToken, "1", StringComparison.OrdinalIgnoreCase);
            if (!SearchUrlBuilder.IsHttpUrl(probe, out _))
                errors.Add($"{label}: Search URL template must be a full http:// or https:// address.");
        }

        if (!string.IsNullOrWhiteSpace(site.ItemLinkPattern))
        {
            try { CompileItemPattern(site.ItemLinkPattern); }
            catch (ArgumentException ex) { errors.Add($"{label}: Item link pattern is not a valid regular expression ({ex.Message})."); }
        }

        if (site.IsSearchable || site.Enabled)
        {
            if (string.IsNullOrWhiteSpace(site.QueryFormat) ||
                !site.QueryFormat.Contains(SearchUrlBuilder.NumberToken, StringComparison.OrdinalIgnoreCase))
                errors.Add($"{label}: Query format must contain {{number}}.");
        }

        if (site.Access == AccessMode.EbayApi)
        {
            if (!EbayMarketplace.IsMatch(site.EbayMarketplaceId ?? ""))
                errors.Add($"{label}: eBay marketplace must look like EBAY_US.");
            if (!EbayCategory.IsMatch(site.EbayCategoryId ?? ""))
                errors.Add($"{label}: eBay category must be a number or empty.");
        }

        if (site.Enabled && !site.IsSearchable)
            errors.Add($"{label}: cannot be enabled until it has a Search URL template and an Item link pattern.");

        return errors;
    }
}
