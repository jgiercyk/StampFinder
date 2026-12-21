namespace StampFinder.Core;

/// <summary>Application-wide settings. Defaults live here and nowhere else.</summary>
public sealed class AppSettings
{
    public string DefaultCountry { get; set; } = "US";
    /// <summary>Column headings of a checklist spreadsheet (the ATA's layout).</summary>
    public string ChecklistColumnCountry { get; set; } = "Country";
    public string ChecklistColumnNumber { get; set; } = "Scott";
    public string ChecklistColumnDescription { get; set; } = "Description";
    public string ChecklistColumnYear { get; set; } = "Year";
    public string ChecklistColumnDenomination { get; set; } = "Denom";

    /// <summary>Country names a checklist may use for DefaultCountry, so "United States 1260" and "US 1260" are one stamp.</summary>
    public List<string> HomeCountryNames { get; set; } = new() { "US", "USA", "U.S.", "United States", "United States of America" };

    public string DefaultQueryFormat { get; set; } = "{country} Scott {number}";
    public string ResearchSampleNumber { get; set; } = "65";
    public string UserAgent { get; set; } = "Mozilla/5.0 (compatible; StampFinder/1.0)";
    public int RequestTimeoutSeconds { get; set; } = 30;
    public int DelayBetweenRequestsMs { get; set; } = 2000;

    /// <summary>
    /// How many searches of a site's official search service (the eBay API) run at once, and the
    /// pause each takes between its requests. A service is built for this; a website read as pages
    /// is still asked one page at a time with DelayBetweenRequestsMs.
    /// </summary>
    public int ApiParallelRequests { get; set; } = 4;
    public int ApiDelayBetweenRequestsMs { get; set; } = 0;

    /// <summary>A website/stamp search that succeeded within this many hours is not repeated (when skipping is ticked).</summary>
    public int SearchFreshHours { get; set; } = 12;

    /// <summary>A running search saves what it has found this often, so stopping it loses nothing.</summary>
    public int SearchSaveEverySeconds { get; set; } = 60;

    /// <summary>
    /// When a website answers "too many requests" (HTTP 429): wait this long and carry on, at most
    /// this many times in one search; after that the site is left alone until the next search.
    /// </summary>
    public int RateLimitPauseSeconds { get; set; } = 300;
    public int RateLimitMaxPauses { get; set; } = 3;
    public int MaxResponseBytes { get; set; } = 5_000_000;
    public int MaxFailuresPerSite { get; set; } = 2;
    public int MaxLogLines { get; set; } = 500;

    /// <summary>Shown beside a wanted stamp that every enabled website was searched for and none has listed.</summary>
    public string NoListingsText { get; set; } = "NA";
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

    /// <summary>Title words for another multiple of the one stamp (shown as type "Other").</summary>
    public List<string> MultipleListingWords { get; set; } = new()
    {
        "pair", "block", "strip", "pane", "multiple", "booklet", "coil roll", "roll",
    };

    public List<string> PlateBlockWords { get; set; } = new() { "plate block", "plate blk", "plate number block", "pb", "pnb" };
    public List<string> SheetWords { get; set; } = new() { "sheet", "sheetlet", "full pane" };
    public List<string> FirstDayCoverWords { get; set; } = new() { "fdc", "first day cover", "first day", "fdi", "cachet", "cacheted", "event cover" };

    /// <summary>
    /// Words for a whole year's issues sold together. Plain "year" is left out on purpose: it is
    /// in stamp names ("Lunar New Year", "Year of the Rabbit").
    /// </summary>
    public List<string> YearSetWords { get; set; } = new()
    {
        "year set", "yearset", "year complete", "complete year", "full year", "commemorative year", "stamp year",
    };

    /// <summary>Words that say a listing is one stamp even when a group word is also present.</summary>
    public List<string> SingleStampWords { get; set; } = new() { "single" };

    /// <summary>Words that mean an unused stamp. "Unused" never counts as "used": words match whole.</summary>
    public List<string> NewConditionWords { get; set; } = new()
    {
        "mint", "mnh", "nh", "never hinged", "unused", "new", "og", "mh", "mlh", "lh", "hinged", "mng", "no gum", "ngai",
    };

    public List<string> UsedConditionWords { get; set; } = new()
    {
        "used", "cancelled", "canceled", "cancel", "postmarked", "cto", "precancel", "precanceled", "postally used",
    };

    /// <summary>Title words for listings that are not wanted and are never shown.</summary>
    public List<string> ExcludedListingWords { get; set; } = new()
    {
        "baseball", "topps", "bowman", "panini", "donruss", "fleer", "upper deck", "trading card", "rookie",
    };

    /// <summary>
    /// Field names looked for in the data a page carries about its listings (read by the built-in
    /// browser), to find each listing's seller, condition and format. A name matches a field
    /// called exactly that, or ending in "_" + that.
    /// </summary>
    /// <summary>Names of the page variables (on window) that hold a site's listing data: Nuxt and Next sites.</summary>
    public List<string> PageDataRoots { get; set; } = new() { "__NUXT__", "__NEXT_DATA__" };
    public List<string> PageDataSellerKeys { get; set; } = new() { "username", "seller", "seller_name", "store_name", "storeName", "sellerName" };
    public List<string> PageDataConditionKeys { get; set; } = new() { "condition" };
    public List<string> PageDataFormatKeys { get; set; } = new() { "stamp_format", "format" };
    /// <summary>Names of the page-data field holding a listing's photo: a web address, or a list whose first entry is one.</summary>
    public List<string> PageDataImageKeys { get; set; } = new() { "images", "image", "image_url", "imageUrl", "thumbnail", "photo" };
    /// <summary>How many listing photos are tried per website before moving on, when one will not download.</summary>
    public int ListingPictureCandidates { get; set; } = 3;
    public List<string> PageDataListedKeys { get; set; } = new() { "start_time", "created_at", "listed_at", "start_date", "date_listed" };

    /// <summary>How many days back, counting today, the "This week" and "This month" choices reach.</summary>
    public int ListedThisWeekDays { get; set; } = 7;
    public int ListedThisMonthDays { get; set; } = 30;

    /// <summary>What joins the two numbers of a catalogue-number range in a title ("1230-1260", "1242/1260").</summary>
    public List<string> ScottRangeSeparators { get; set; } = new() { "-", "\u2013", "\u2014", "/", "to", "thru", "through" };

    /// <summary>The widest run of catalogue numbers still taken as a range; wider is a number beside a year ("#1260 - 1964").</summary>
    public int MaxScottRangeSpan { get; set; } = 200;

    /// <summary>Of those words, the ones that are only a label when a number follows ("Lot 126").</summary>
    public List<string> GroupNumberedLabelWords { get; set; } = new() { "lot" };

    /// <summary>
    /// Of those words, the ones that name where a stamp comes from, not a group, when someone's
    /// name or a label mark is attached: "MCHs Collection_ US #1529", "from my collection".
    /// </summary>
    public List<string> GroupOwnedLabelWords { get; set; } = new() { "collection", "estate" };

    /// <summary>Words before such a word that make it somebody's ("my collection"); a possessive 's counts too.</summary>
    public List<string> GroupOwnerWords { get; set; } = new() { "my", "our", "his", "her", "their" };

    /// <summary>Marks straight after such a word that make it a heading ("Collection_", "Collection:").</summary>
    public List<string> GroupLabelMarks { get; set; } = new() { "_", ":" };

    /// <summary>Fewest copies of the one stamp sold together for a listing to be typed "Quantity" ("100 used Scott 1173").</summary>
    public int QuantityMinimum { get; set; } = 5;

    /// <summary>A larger count than this is not a count of stamps (a stock number, a catalogue value).</summary>
    public int QuantityMaximum { get; set; } = 10000;

    /// <summary>Words a count stands in front of ("100 stamps", "50 used copies"). Written as they appear: plurals are not added.</summary>
    public List<string> QuantityUnitWords { get; set; } = new() { "stamps", "copies", "pcs", "pieces", "singles", "examples" };

    /// <summary>Words a count follows with "of" ("lot of 100", "bundle of 50"); plurals match too.</summary>
    public List<string> QuantityPackWords { get; set; } = new() { "lot", "bundle", "pack", "packet", "group", "bag", "qty", "quantity" };

    /// <summary>
    /// Words that say the stamps counted are different ones, so the listing is a mix, not a
    /// quantity of the one stamp: "Set of 6 Stamps", "Lot of 10, Scott #'s 1225, 1229".
    /// </summary>
    public List<string> MixedLotWords { get; set; } = new()
    {
        "different", "diff", "mixed", "mixture", "mix", "assorted", "assortment", "various", "worldwide", "accumulation", "kiloware",
        "set", "#s", "#'s", "nos",
    };

    /// <summary>How long the built-in browser lets a page's scripts run before the page is read.</summary>
    public int BrowserSettleMs { get; set; } = 2500;

    /// <summary>How long the built-in browser waits for a bot-check page to clear by itself.</summary>
    public int BrowserChallengeWaitSeconds { get; set; } = 15;

    public string EbayTokenUrl { get; set; } = "https://api.ebay.com/identity/v1/oauth2/token";
    public string EbaySearchUrl { get; set; } = "https://api.ebay.com/buy/browse/v1/item_summary/search";
    public string EbayScope { get; set; } = "https://api.ebay.com/oauth/api_scope";

    /// <summary>Pages the research instructions send the user to for eBay API keys.</summary>
    public string EbayDeveloperSiteUrl { get; set; } = "https://developer.ebay.com";
    public string EbayKeysPageUrl { get; set; } = "https://developer.ebay.com/my/keys";
    public string EbayDefaultMarketplaceId { get; set; } = "EBAY_US";
    public int EbayPageSize { get; set; } = 200;

    /// <summary>HipStamp's official API: the active listings of every seller, searched by words.</summary>
    public string HipStampSearchUrl { get; set; } = "https://www.hipstamp.com/api/listings";
    public string HipStampKeyHeader { get; set; } = "X-ApiKey";

    /// <summary>Hosts searched through the HipStamp API once a key is stored (HipStamp's sister sites need their own keys).</summary>
    public List<string> HipStampHosts { get; set; } = new() { "hipstamp.com", "www.hipstamp.com" };

    /// <summary>Listings per request; HipStamp allows at most 100.</summary>
    public int HipStampPageSize { get; set; } = 100;

    /// <summary>
    /// HipStamp allows 10 requests a second and 10,000 a day. Two searches at a time, each
    /// pausing this long between its requests, stays well under the first.
    /// </summary>
    public int HipStampParallelRequests { get; set; } = 2;
    public int HipStampDelayBetweenRequestsMs { get; set; } = 250;

    /// <summary>HipStamp gives listing times as clock time in this Windows time zone (US Eastern), with no offset.</summary>
    public string HipStampTimeZoneId { get; set; } = "Eastern Standard Time";

    /// <summary>Prices in this currency are shown with a $ sign, as on HipStamp's own pages; others as "amount CODE".</summary>
    public string HipStampDollarCurrency { get; set; } = "USD";

    /// <summary>Where the owner is told to ask for a HipStamp API key.</summary>
    public string HipStampApiDocsUrl { get; set; } = "https://hip-ecommerce.readme.io/reference/api-basics";

    /// <summary>Dealer catalogue searched for a stamp's picture; its results show "number - description" pictures.</summary>
    public string CatalogPictureSiteName { get; set; } = "mysticstamp.com";
    public string CatalogPictureSearchUrlTemplate { get; set; } = "https://www.mysticstamp.com/shop/?search_query={query}";
    public string CatalogPictureQueryFormat { get; set; } = "{number}";

    /// <summary>What separates the catalogue number from the description in the catalogue's picture captions ("65 - 1861-62 3c...").</summary>
    public string CatalogPictureCaptionSeparator { get; set; } = " - ";

    /// <summary>A picture whose address contains one of these is the catalogue's "no picture yet" stand-in, not the stamp.</summary>
    public List<string> CatalogPicturePlaceholderMarkers { get; set; } = new() { "coming-soon" };

    /// <summary>Countries (as typed on the want list) the catalogue covers; others go straight to the image search.</summary>
    /// <summary>Public page listing topic names (the ATA's checklist topics); only the names are read.</summary>
    public string TopicIndexUrl { get; set; } = "https://americantopicalassn.org/Checklist-Topics";

    /// <summary>Where a topic name sits in that page, and the text its line must carry to count as a topic.</summary>
    public string TopicIndexNameSelector { get; set; } = "p > strong";
    public string TopicIndexMarker { get; set; } = "List Number";

    /// <summary>Catalogue search used for topic suggestions; {query} is the search word, {page} the results page.</summary>
    public string TopicSearchUrlTemplate { get; set; } = "https://www.mysticstamp.com/shop/?tab=products&search_query={query}&productsPage={page}";

    /// <summary>The country the suggested catalogue numbers belong to.</summary>
    public string TopicSuggestionCountry { get; set; } = "US";

    /// <summary>What a single stamp's number looks like in the catalogue's captions (sets "2470-74" and coins "CNS1065" do not match).</summary>
    public string TopicNumberPattern { get; set; } = @"^(?:[A-Z]{1,2}\d{1,4}[A-Za-z]?|\d{1,4}[A-Za-z]?|\d{1,2}T\d{1,3})$";

    /// <summary>
    /// Letter prefixes the catalogue uses for its own stock numbers, not Scott numbers
    /// (Mystic's "AC324" is one of its event covers); items numbered that way are not suggested.
    /// </summary>
    public List<string> TopicHouseNumberPrefixes { get; set; } = new() { "AC" };

    /// <summary>eBay category whose listings carry a topic (261 = United States stamps) and the name of that item detail.</summary>
    public string EbayTopicCategoryId { get; set; } = "261";
    public string EbayTopicAspectName { get; set; } = "Topic";

    /// <summary>Topic values that say nothing.</summary>
    public List<string> EbayTopicIgnoredValues { get; set; } = new() { "Not Specified" };

    /// <summary>Most pages of eBay listings read for one topic (a page is EbayPageSize listings).</summary>
    public int EbayTopicMaxPages { get; set; } = 3;

    /// <summary>
    /// eBay categories searched for the search words themselves, one request each (eBay takes one
    /// category per request): all stamps, then each part of the world on its own, because eBay's
    /// best-match order fills the all-stamps answer with home-country listings. In order: Stamps,
    /// Canada, Great Britain, Europe, Topical, British Colonies, Caribbean, Asia, Latin America,
    /// Worldwide, Middle East, Africa, Australia and Oceania.
    /// </summary>
    public List<string> EbayKeywordCategoryIds { get; set; } = new()
        { "260", "3478", "3499", "4742", "4752", "65174", "179377", "181416", "181417", "181420", "181422", "181423", "181424" };

    /// <summary>Most pages of eBay listings read for one search word in one category.</summary>
    public int EbayKeywordMaxPages { get; set; } = 1;

    /// <summary>Sellers that must name a number in a search-word listing for it to be suggested; the search word is in the title, so one is enough.</summary>
    public int EbayKeywordMinSellers { get; set; } = 1;

    /// <summary>
    /// Country names looked for in a listing's title, and at the start of the category a seller
    /// filed it under, to tell which country a suggested stamp belongs to.
    /// </summary>
    public List<string> TopicCountryNames { get; set; } = new() { "Afghanistan", "Aland", "Albania", "Algeria", "Andorra", "Angola", "Anguilla", "Antigua", "Argentina", "Armenia", "Aruba", "Ascension", "Australia", "Austria", "Azerbaijan", "Bahamas", "Bahrain", "Bangladesh", "Barbados", "Barbuda", "Belarus", "Belgium", "Belize", "Benin", "Bermuda", "Bhutan", "Bolivia", "Bosnia", "Botswana", "Brazil", "British Antarctic Territory", "British Virgin Islands", "Brunei", "Bulgaria", "Burkina Faso", "Burma", "Burundi", "Cambodia", "Cameroon", "Cameroun", "Canada", "Cape Verde", "Cayman Islands", "Central African Republic", "Ceylon", "Chad", "Chile", "China", "Christmas Island", "Cocos Islands", "Colombia", "Comoro Islands", "Comoros", "Congo", "Cook Islands", "Costa Rica", "Croatia", "Cuba", "Curacao", "Cyprus", "Czech Republic", "Czechoslovakia", "Dahomey", "Denmark", "Djibouti", "Dominica", "Dominican Republic", "Ecuador", "Egypt", "El Salvador", "Equatorial Guinea", "Eritrea", "Estonia", "Ethiopia", "Falkland Islands", "Faroe Islands", "Fiji", "Finland", "France", "French Polynesia", "French Southern and Antarctic Territories", "Gabon", "Gambia", "Georgia", "Germany", "Ghana", "Gibraltar", "Great Britain", "Greece", "Greenland", "Grenada", "Guatemala", "Guernsey", "Guinea", "Guinea-Bissau", "Guyana", "Haiti", "Honduras", "Hong Kong", "Hungary", "Iceland", "India", "Indonesia", "Iran", "Iraq", "Ireland", "Isle of Man", "Israel", "Italy", "Ivory Coast", "Jamaica", "Japan", "Jersey", "Jordan", "Kazakhstan", "Kenya", "Kiribati", "Korea", "Kuwait", "Kyrgyzstan", "Laos", "Latvia", "Lebanon", "Lesotho", "Liberia", "Libya", "Liechtenstein", "Lithuania", "Luxembourg", "Macao", "Macau", "Macedonia", "Madagascar", "Malagasy", "Malawi", "Malaysia", "Maldives", "Mali", "Malta", "Marshall Islands", "Mauritania", "Mauritius", "Mexico", "Micronesia", "Moldova", "Monaco", "Mongolia", "Montenegro", "Montserrat", "Morocco", "Mozambique", "Namibia", "Nauru", "Nepal", "Netherlands", "Netherlands Antilles", "Nevis", "New Caledonia", "New Zealand", "Nicaragua", "Niger", "Nigeria", "Niue", "Norfolk Island", "North Korea", "Norway", "Oman", "Pakistan", "Palau", "Panama", "Papua New Guinea", "Paraguay", "Peru", "Philippines", "Pitcairn Islands", "Poland", "Portugal", "Qatar", "Rhodesia", "Romania", "Russia", "Rwanda", "Samoa", "San Marino", "Saudi Arabia", "Senegal", "Serbia", "Seychelles", "Sierra Leone", "Singapore", "Slovakia", "Slovenia", "Solomon Islands", "Somalia", "South Africa", "South Korea", "Soviet Union", "Spain", "Sri Lanka", "St. Helena", "St. Kitts", "St. Lucia", "St. Vincent", "Sudan", "Suriname", "Surinam", "Swaziland", "Sweden", "Switzerland", "Syria", "Taiwan", "Tajikistan", "Tanzania", "Thailand", "Togo", "Tonga", "Trinidad", "Tristan da Cunha", "Tunisia", "Turkey", "Turkmenistan", "Turks and Caicos", "Tuvalu", "Uganda", "Ukraine", "United Arab Emirates", "United Nations", "Upper Volta", "Uruguay", "USSR", "Uzbekistan", "Vanuatu", "Vatican City", "Vatican", "Venezuela", "Vietnam", "Wallis and Futuna", "Yemen", "Yugoslavia", "Zaire", "Zambia", "Zimbabwe" };

    /// <summary>
    /// Keep a found listing only when its year can be the wanted stamp's (see IssueYear): the
    /// years in the stamp's notes against the years in the title, this many years apart at most.
    /// Wide on purpose: sellers and catalogues disagree by a few years on the same stamp, and a
    /// reprint or overprint is dated later; only another era's stamp is ruled out.
    /// </summary>
    public bool MatchIssueYear { get; set; } = true;
    public int IssueYearTolerance { get; set; } = 15;

    /// <summary>
    /// Countries whose name in a title decides, wherever it stands: "CHINA TAIWAN Sc#3851" is a
    /// Taiwan stamp, not a China one, and Scott numbers the two separately.
    /// </summary>
    public List<string> CountryNamesThatDecide { get; set; } = new() { "Taiwan", "Formosa" };

    /// <summary>
    /// Keep a found listing only when it is a stamp of the wanted country (see ListingCountry):
    /// every country numbers its stamps from 1, and a website's search mixes them.
    /// </summary>
    public bool MatchListingCountry { get; set; } = true;

    /// <summary>Other names sellers write for a country on a wanted list; any of them in a title names that country.</summary>
    public Dictionary<string, List<string>> CountryOtherNames { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["United Nations"] = new() { "UN", "U.N.", "UNO" },
        ["China"] = new() { "PRC", "P.R.C.", "P.R. China", "PR China", "Chinese" },
        ["Taiwan"] = new() { "ROC", "Formosa", "Republic of China" },
        ["Russia"] = new() { "USSR", "Soviet Union", "CCCP", "Russian" },
        ["Great Britain"] = new() { "GB", "UK", "U.K.", "United Kingdom", "Britain", "England", "British" },
        ["Germany"] = new() { "German", "Deutschland", "DDR", "GDR", "Berlin", "Reich" },
        ["Korea"] = new() { "DPRK", "Korean" },
        ["North Korea"] = new() { "DPRK", "Korea" },
        ["South Korea"] = new() { "Korea" },
        ["Central African Republic"] = new() { "Central Africa", "Central African", "Centrafricaine", "CAR" },
        ["Netherlands"] = new() { "Holland", "Nederland", "Dutch" },
        ["St. Vincent"] = new() { "St Vincent", "Saint Vincent" },
        ["St. Lucia"] = new() { "St Lucia", "Saint Lucia" },
        ["St. Kitts"] = new() { "St Kitts", "Saint Kitts" },
        ["St. Helena"] = new() { "St Helena", "Saint Helena" },
        ["Ivory Coast"] = new() { "Cote d'Ivoire", "Côte d'Ivoire" },
        ["Macao"] = new() { "Macau" },
        ["Macau"] = new() { "Macao" },
        ["Vatican City"] = new() { "Vatican" },
        ["Japan"] = new() { "Japanese", "Nippon" },
        ["Guinea-Bissau"] = new() { "Guinea Bissau", "Guine-Bissau" },
        ["Congo"] = new() { "Zaire" },
        ["Antigua"] = new() { "Barbuda" },
        ["Maldives"] = new() { "Maldive", "Maldive Islands" },
        ["Australia"] = new() { "Australian" },
        ["Canada"] = new() { "Canadian" },
        ["France"] = new() { "French" },
    };

    /// <summary>Words that show a title's numbers are from another catalogue (Michel, Stanley Gibbons, Yvert), not Scott.</summary>
    public List<string> TitleOtherCatalogWords { get; set; } = new() { "Mi", "Mi.", "Michel", "SG", "Gibbons", "Yv", "Yvert", "YT", "Facit", "Zumstein", "COB", "Cob" };

    /// <summary>A number must be named by at least this many different eBay sellers under the topic to be suggested; a seller mislabels the odd item.</summary>
    public int EbayTopicMinSellers { get; set; } = 2;

    /// <summary>
    /// How a listing title names a catalogue number: after "Scott", "Sc" or "#". Group 1 is the
    /// number. The first number of a run ("#1953-2002") is not taken: that is a set.
    /// </summary>
    public string TitleScottNumberPattern { get; set; } = @"(?:scott|sc\.?|#)\s*#?\s*([A-Za-z]{0,2}\d{1,4}[A-Za-z]?)(?![\p{L}\p{N}])(?!\s*[-–/&]\s*#?\d)";

    /// <summary>
    /// A home-country telegraph stamp's number in a listing title ("16T99", "#16t101"): digits, T, digits.
    /// The shape is its own mark, so no "Scott" or "#" is needed. Neither end of a run
    /// ("16T99-16T103") is taken: that is a set or a booklet. Group 1 is the number.
    /// </summary>
    public string TitleTelegraphNumberPattern { get; set; } = @"(?<![\p{L}\p{N}])(?<![-–/&,]\s*#?)(\d{1,2}T\d{1,3})(?![\p{L}\p{N}])(?!\s*[-–/&,]\s*#?\d)";

    /// <summary>
    /// The same for a stamp of another country, where only "Scott" or "Sc" marks a Scott number:
    /// a bare "#35" there is as often a seller's own sheet number or another catalogue's.
    /// </summary>
    public string TitleForeignScottNumberPattern { get; set; } = @"(?<![\p{L}])(?:scott|sc)(?![\p{L}])\.?\s*#?\s*([A-Za-z]{0,2}\d{1,4}[A-Za-z]?)(?![\p{L}\p{N}])(?!\s*[-–/&]\s*#?\d)";

    /// <summary>
    /// How a catalogue caption for another country's stamp starts: the year, then the country
    /// ("2000 Marshall Islands"). Group 1 is the rest of the caption after the year.
    /// </summary>
    public string CatalogForeignCaptionPattern { get; set; } = @"^\d{4}\s+(.+)$";

    /// <summary>
    /// A listing whose title has one of these is not a source of suggestions: on a cover the topic
    /// word usually describes the envelope's picture or its maker ("on Panda cachet"), not the stamp.
    /// </summary>
    public List<string> TopicSuggestionSkipWords { get; set; } = new() { "FDC", "FDCs", "cachet", "cachets", "cacheted", "cover", "covers", "first day", "postal history", "postmark", "cancel" };

    /// <summary>
    /// Letter prefixes the catalogue puts on another issuer's Scott numbers, and that issuer:
    /// its "UN1042" is United Nations 1042.
    /// </summary>
    public Dictionary<string, string> CatalogCountryPrefixes { get; set; } = new() { ["UN"] = "United Nations" };

    /// <summary>Most result pages read for one search word.</summary>
    public int TopicMaxPagesPerKeyword { get; set; } = 6;

    /// <summary>
    /// The catalogue's product search service, which its category pages load their items from
    /// (Mystic: Searchspring, read live 2026-12-18). {topic} is the category path, {page} the page
    /// and {size} the items on a page.
    /// </summary>
    public string CatalogTopicApiUrlTemplate { get; set; } =
        "https://zyfff9.a.searchspring.io/api/search/search.json?siteId=zyfff9&resultsFormat=native&resultsPerPage={size}&page={page}&filter.categories_hierarchy={topic}";

    /// <summary>The field of the service's answer that lists the categories, and what separates the parts of a category path.</summary>
    public string CatalogTopicFacetField { get; set; } = "categories_hierarchy";
    public string CatalogTopicSeparator { get; set; } = ">";

    /// <summary>The top categories offered when picking a catalogue topic; the ones below are read from the catalogue.</summary>
    public List<string> CatalogTopicRoots { get; set; } = new() { "US Stamps", "Worldwide" };

    /// <summary>The catalogue's own address (its item and picture links are relative to it), and the name offered for a list started from a topic.</summary>
    public string CatalogTopicSiteUrl { get; set; } = "https://www.mysticstamp.com/";
    public string CatalogTopicListNameFormat { get; set; } = "{topic} - combined";

    /// <summary>Items asked for at a time (the catalogue's own page offers 96), the most pages read for one topic, and the pause between pages.</summary>
    public int CatalogTopicPageSize { get; set; } = 96;
    public int CatalogTopicMaxPages { get; set; } = 60;
    public int CatalogTopicDelayMs { get; set; } = 3000;

    /// <summary>Pause between the small requests that find out which of the categories on show have topics below them.</summary>
    public int CatalogTopicCheckDelayMs { get; set; } = 200;

    /// <summary>What one stamp's number looks like in a catalogue topic ("1909", "C23a", "RW1", "15TO7", "127Cd").</summary>
    public string CatalogTopicNumberPattern { get; set; } = @"^(?:[A-Z]{1,3}\d{1,4}[A-Za-z]{0,2}|\d{1,4}[A-Za-z]{0,2}|\d{1,2}T[A-Z]?\d{1,3}[a-z]?)$";

    /// <summary>
    /// A plain set the catalogue sells as one item: letters, first number, last number ("54-55",
    /// "C19-20"). Each stamp of it goes on the list, up to CatalogTopicMaxSetSize stamps.
    /// </summary>
    public string CatalogTopicSetPattern { get; set; } = @"^([A-Z]{0,3})(\d{1,4})-(\d{1,4})$";
    public int CatalogTopicMaxSetSize { get; set; } = 20;

    /// <summary>The catalogue's own stock prefixes (event covers, Disney sheets) and stock "countries": not Scott-numbered stamps.</summary>
    public List<string> CatalogTopicHouseNumberPrefixes { get; set; } = new() { "AC", "MDS" };
    public List<string> CatalogTopicSkipCountries { get; set; } = new() { "Worldwide Stamps" };

    /// <summary>Bits of a topic name that are not worth searching for.</summary>
    public List<string> TopicFillerWords { get; set; } = new() { "etc", "misc", "other", "general", "various" };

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

    /// <summary>HipStamp's official API, using the owner's API key.</summary>
    HipStampApi,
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

    public WantedStamp Clone() => (WantedStamp)MemberwiseClone();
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

    /// <summary>True when the site is searched through its official search service, not by reading its pages.</summary>
    public bool IsService => Access is AccessMode.EbayApi or AccessMode.HipStampApi;

    public bool IsSearchable => Access == AccessMode.EbayApi
        ? !string.IsNullOrWhiteSpace(EbayMarketplaceId)
        : Access == AccessMode.HipStampApi   // the address and key are settings; the site needs only its search words
        || !string.IsNullOrWhiteSpace(SearchUrlTemplate) && !string.IsNullOrWhiteSpace(ItemLinkPattern);

    public SiteConfig Clone() => (SiteConfig)MemberwiseClone();
}

public sealed class AppConfig
{
    public const int CurrentSchemaVersion = 3;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public AppSettings Settings { get; set; } = new();
    /// <summary>The owner's own wanted list (the "custom list").</summary>
    public List<WantedStamp> Wanted { get; set; } = new();

    /// <summary>Wanted lists imported from checklist spreadsheets, one per checklist.</summary>
    public List<WantedList> Checklists { get; set; } = new();

    /// <summary>The name of the checklist in use; empty means the custom list. Only one list is in use at a time.</summary>
    public string ActiveList { get; set; } = "";

    public List<SiteConfig> Sites { get; set; } = new();

    /// <summary>The checklist in use, or null when the custom list is.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public WantedList? ActiveChecklist =>
        ActiveList.Length == 0 ? null : Checklists.FirstOrDefault(l => string.Equals(l.Name, ActiveList, StringComparison.OrdinalIgnoreCase));

    /// <summary>The stamps of the list in use: searches, results and filters work on these only.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public List<WantedStamp> ActiveWanted => ActiveChecklist?.Stamps ?? Wanted;

    /// <summary>False only while an imported checklist is the list in use.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool ActiveIsEditable => ActiveChecklist?.Editable ?? true;
}

/// <summary>A wanted list besides the custom list: imported from a checklist spreadsheet, or made by the user from topic suggestions. Kept in the data folder only.</summary>
public sealed class WantedList
{
    public string Name { get; set; } = "";

    /// <summary>The file it was imported from, for the owner's reference.</summary>
    public string Source { get; set; } = "";

    /// <summary>True for a list the user made (from topic suggestions): stamps can be added, changed and removed. A checklist is not edited.</summary>
    public bool Editable { get; set; }

    /// <summary>The catalogue category this list was started from ("US Stamps>Stamp Types>Telegraph"); empty for any other list. The category can be read into such a list again.</summary>
    public string CatalogTopic { get; set; } = "";

    public List<WantedStamp> Stamps { get; set; } = new();
}

/// <summary>One listing currently offered on a site for one wanted stamp.</summary>
public sealed class Listing
{
    /// <summary>The application's own number for this listing; never reused while results are kept.</summary>
    public long Id { get; set; }

    /// <summary>
    /// Website + the site's item identity + the day it was listed. The same item listed again on
    /// a later day has a different business key and is a new listing.
    /// </summary>
    public string BusinessKey { get; set; } = "";

    /// <summary>When the website says the item was listed; null when it does not say.</summary>
    public DateTime? ListedUtc { get; set; }

    public string Site { get; set; } = "";
    public string WantedKey { get; set; } = "";
    public string ItemKey { get; set; } = "";
    public string Title { get; set; } = "";
    public string Price { get; set; } = "";

    /// <summary>Address of the listing's own page on the website. Every stored listing has one.</summary>
    public string Url { get; set; } = "";
    public DateTime FirstSeenUtc { get; set; }

    /// <summary>True when the listing first appeared in the most recent search.</summary>
    public bool IsNew { get; set; }

    /// <summary>Who is selling it, when the website says.</summary>
    public string Seller { get; set; } = "";

    /// <summary>What the website itself says about condition and format (eBay category, HipStamp item details); may be empty.</summary>
    public string SourceCondition { get; set; } = "";
    public string SourceFormat { get; set; } = "";

    /// <summary>Address of the listing's own picture, when the website gave one; empty for listings saved before this was kept.</summary>
    public string ImageUrl { get; set; } = "";
}

public sealed class SiteStatus
{
    public DateTime LastSearchUtc { get; set; }
    public bool Ok { get; set; }
    public string Message { get; set; } = "";
}

public sealed class ResultsFile
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    /// <summary>The Id the next new listing gets.</summary>
    public long NextListingId { get; set; } = 1;
    public DateTime? LastSearchUtc { get; set; }
    public List<Listing> Listings { get; set; } = new();
    public Dictionary<string, SiteStatus> SiteStatus { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>When each website/stamp search last succeeded (key: <see cref="ResultMerger.PairKey"/>).</summary>
    public Dictionary<string, DateTime> Searched { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>The filter boxes above the results as last set; remembered between runs.</summary>
public sealed class ViewState
{
    public List<StampCondition> Conditions { get; set; } = new() { StampCondition.New, StampCondition.Used, StampCondition.Unspecified };

    /// <summary>Sheets and year sets start unticked: the owner does not collect them.</summary>
    public List<ListingType> Types { get; set; } = new()
    {
        ListingType.Individual, ListingType.PlateBlock, ListingType.Collection, ListingType.FirstDayCover, ListingType.Other,
    };

    /// <summary>
    /// The types there was a tick box for when this was saved. A type added to StampFinder later
    /// is not in it, and starts ticked instead of silently hidden (see <see cref="AdmitNewTypes"/>).
    /// </summary>
    public List<ListingType> KnownTypes { get; set; } = new()
    {
        ListingType.Individual, ListingType.PlateBlock, ListingType.Sheet, ListingType.Collection,
        ListingType.FirstDayCover, ListingType.Other, ListingType.YearSet,
    };

    /// <summary>Ticks every type this saved view has never had a box for.</summary>
    public void AdmitNewTypes()
    {
        foreach (var type in Enum.GetValues<ListingType>().Where(t => !KnownTypes.Contains(t)))
        {
            KnownTypes.Add(type);
            if (!Types.Contains(type)) Types.Add(type);
        }
    }

    /// <summary>Whether Search Now leaves alone the searches done within <see cref="AppSettings.SearchFreshHours"/>.</summary>
    public bool SkipFreshSearches { get; set; } = true;

    /// <summary>Websites unticked in the Website boxes. Stored as the hidden ones so a newly added website shows.</summary>
    public List<string> HiddenSites { get; set; } = new();

    public ListedWithin Listed { get; set; } = ListedWithin.All;

    /// <summary>First and last day (local) for the Custom choice.</summary>
    public DateTime? CustomFrom { get; set; }
    public DateTime? CustomTo { get; set; }

    /// <summary>The results column the user sorted by (its name); empty for the built-in order, new listings first.</summary>
    public string SortColumn { get; set; } = "";
    public bool SortDescending { get; set; }

    /// <summary>Column the wanted list is sorted by; empty = country then Scott number.</summary>
    public string WantedSortColumn { get; set; } = "";
    public bool WantedSortDescending { get; set; }
}
