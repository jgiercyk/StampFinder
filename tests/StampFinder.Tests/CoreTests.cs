using StampFinder.Core;

namespace StampFinder.Tests;

internal sealed class FakeFetcher : IPageFetcher
{
    private readonly Dictionary<string, (int Status, string Body)> _pages = new();
    public List<string> Requested { get; } = new();

    public FakeFetcher Add(string url, string body, int status = 200)
    {
        _pages[url] = (status, body);
        return this;
    }

    public Task<FetchResult> GetAsync(Uri uri, CancellationToken ct)
    {
        lock (Requested) Requested.Add(uri.AbsoluteUri);
        return Task.FromResult(_pages.TryGetValue(uri.AbsoluteUri, out var page)
            ? new FetchResult { FinalUri = uri, Status = page.Status, Html = page.Body }
            : new FetchResult { FinalUri = uri, Status = 404 });
    }
}

internal static class Make
{
    public static readonly DateTime T1 = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime T2 = new(2026, 1, 2, 12, 0, 0, DateTimeKind.Utc);
    public static readonly AppSettings FastSettings = new() { DelayBetweenRequestsMs = 0 };

    public static WantedStamp Stamp(string number) => new() { Country = "US", Number = number };

    public static SiteConfig Site(string name = "Shop") => new()
    {
        Name = name,
        HomeUrl = "https://shop.test/",
        SearchUrlTemplate = "https://shop.test/search?q={query}",
        QueryFormat = "{country} Scott {number}",
        ItemLinkPattern = @"^/item/\d+",
        Enabled = true,
    };

    public static AppConfig Config(params string[] numbers) => new()
    {
        Wanted = numbers.Select(Stamp).ToList(),
        Sites = { Site() },
    };

    public static PairOutcome Ok(string wantedKey, params string[] itemKeys) => new()
    {
        Site = "Shop",
        WantedKey = wantedKey,
        Success = true,
        Items = itemKeys.Select(k => new FoundItem(k, "https://shop.test/item/" + k, "Stamp " + k, "$1.00")).ToList(),
    };

    public static PairOutcome Fail(string wantedKey) =>
        new() { Site = "Shop", WantedKey = wantedKey, Success = false, Error = "HTTP 403" };

    public static string ResultsPage(params (int Id, string Title)[] items) =>
        "<html><body><nav><a href='/about'>About</a></nav>" +
        string.Concat(items.Select(i => $"<div class='card'><a href='/item/{i.Id}?ref=abc'>{i.Title}</a><span>$12.50</span></div>")) +
        "</body></html>";
}

public class ResultMergerTests
{
    [Fact]
    public void Second_search_removes_missing_listings_and_flags_new_ones()
    {
        var config = Make.Config("65");
        var first = ResultMerger.Merge(new ResultsFile(), new[] { Make.Ok("US 65", "1", "2", "3") }, config, Make.T1);
        Assert.Equal(3, first.Added);
        Assert.All(first.Results.Listings, l => Assert.True(l.IsNew));

        var second = ResultMerger.Merge(first.Results, new[] { Make.Ok("US 65", "2", "3", "4") }, config, Make.T2);

        Assert.Equal(new[] { "2", "3", "4" }, second.Results.Listings.Select(l => l.ItemKey).OrderBy(k => k));
        Assert.Equal(new[] { "4" }, second.Results.Listings.Where(l => l.IsNew).Select(l => l.ItemKey));
        Assert.Equal((1, 1, 2), (second.Added, second.Removed, second.Unchanged));
        Assert.Equal(Make.T1, second.Results.Listings.Single(l => l.ItemKey == "2").FirstSeenUtc);
        Assert.Equal(Make.T2, second.Results.Listings.Single(l => l.ItemKey == "4").FirstSeenUtc);
    }

    [Fact]
    public void Failed_search_keeps_earlier_listings_and_clears_their_new_flag()
    {
        var config = Make.Config("65");
        var first = ResultMerger.Merge(new ResultsFile(), new[] { Make.Ok("US 65", "1", "2") }, config, Make.T1);

        var second = ResultMerger.Merge(first.Results, new[] { Make.Fail("US 65") }, config, Make.T2);

        Assert.Equal(2, second.Results.Listings.Count);
        Assert.Equal(2, second.CarriedOver);
        Assert.Equal(0, second.Removed);
        Assert.DoesNotContain(second.Results.Listings, l => l.IsNew);
        Assert.False(second.Results.SiteStatus["Shop"].Ok);
    }

    [Fact]
    public void Successful_empty_search_removes_everything_for_that_stamp_only()
    {
        var config = Make.Config("65", "73");
        var first = ResultMerger.Merge(new ResultsFile(),
            new[] { Make.Ok("US 65", "1"), Make.Ok("US 73", "9") }, config, Make.T1);

        var second = ResultMerger.Merge(first.Results,
            new[] { Make.Ok("US 65"), Make.Ok("US 73", "9") }, config, Make.T2);

        Assert.Equal("9", Assert.Single(second.Results.Listings).ItemKey);
        Assert.Equal(1, second.Removed);
    }

    [Fact]
    public void Listings_for_unwanted_stamps_are_dropped()
    {
        var first = ResultMerger.Merge(new ResultsFile(),
            new[] { Make.Ok("US 65", "1"), Make.Ok("US 73", "9") }, Make.Config("65", "73"), Make.T1);

        var config = Make.Config("65");
        var merged = ResultMerger.Merge(first.Results, Array.Empty<PairOutcome>(), config, Make.T2);
        Assert.Equal("US 65", Assert.Single(merged.Results.Listings).WantedKey);

        Assert.Equal(1, ResultMerger.Prune(first.Results, config));
        Assert.Equal("US 65", Assert.Single(first.Results.Listings).WantedKey);
    }

    [Fact]
    public void Duplicate_items_in_one_search_are_stored_once()
    {
        var merged = ResultMerger.Merge(new ResultsFile(), new[] { Make.Ok("US 65", "1", "1") }, Make.Config("65"), Make.T1);
        Assert.Single(merged.Results.Listings);
    }
}

public class ScottNumberTests
{
    [Theory]
    [InlineData("US Scott #65 3c rose", "65", true)]
    [InlineData("SC#65 used", "65", true)]
    [InlineData("Scott 65, 66 and 67", "65", true)]
    [InlineData("1865 issue", "65", false)]
    [InlineData("Scott 65a variety", "65", false)]
    [InlineData("Scott 165", "65", false)]
    [InlineData("nice stamp $65", "65", false)]
    [InlineData("priced 65.00", "65", false)]
    [InlineData("Lot 65 United States SC#588", "65", false)]
    [InlineData("Airmail C3a inverted", "c3a", true)]
    [InlineData("", "65", false)]
    [InlineData("Togo 2001 - Cats - Sheet of 6 - Scott 1971 - MNH", "6", false)]
    [InlineData("Chad Scott #101-102, Set of 2, MNH", "2", false)]
    [InlineData("Togo 1980 Olympics 6 Stamps Scott #1050", "6", false)]
    [InlineData("Togo Scott 6 used", "6", true)]
    [InlineData("US Scott # 2087, Health Research, 1984 20c Stamp, MNH", "1984", false)]
    [InlineData("CHINA 1985, LANTERNS FOLK FESTIVAL, Scott 1969-1972, MNH", "1985", false)]
    [InlineData("PRC CHINA Sc# 1985 Giant Panda First Day Cover", "1985", true)]
    [InlineData("China Scott 1983-1987 pandas", "1987", true)]
    [InlineData("US #1983, 1984 and 1985 state birds", "1985", true)]
    [InlineData("US Cachet - Colorano #1984", "1984", true)]
    [InlineData("US 1987-1988 year sets", "1987", false)]
    [InlineData("Scott 3000 MNH", "3000", true)]
    [InlineData("CHINA Prc #1998-1999, J115, 1985  release on Governor Lin over opium war, MNH", "1985", false)]
    [InlineData("Commemorative cover, PRC, Hanicapped census, Scott #B6, 1987", "1987", false)]
    [InlineData("US Scott 367 368 370 Stamp Lot Used", "370", true)]
    public void Mention_requires_a_whole_token(string title, string number, bool expected) =>
        Assert.Equal(expected, ScottNumber.IsMentionedIn(title, number));

    [Theory]
    [InlineData("65", true)]
    [InlineData("C3a", true)]
    [InlineData("RW1", true)]
    [InlineData("65-E15h", true)]
    [InlineData("", false)]
    [InlineData("abc", false)]
    [InlineData("6 5", false)]
    [InlineData("1234567890123456", false)]
    public void Validity(string number, bool expected) => Assert.Equal(expected, ScottNumber.IsValid(number));
}

public class ListingExtractorTests
{
    private static readonly Uri Page = new("https://shop.test/search?q=x");

    [Fact]
    public void Extracts_listing_links_with_title_price_and_stable_key()
    {
        var html = Make.ResultsPage((101, "US Scott 65 used"), (102, "US Scott 73 mint"));
        var items = ListingExtractor.Extract(html, Page, ConfigValidator.CompileItemPattern(@"^/item/\d+"));

        Assert.Equal(2, items.Count);
        Assert.Equal("shop.test/item/101", items[0].ItemKey);
        Assert.Equal("https://shop.test/item/101?ref=abc", items[0].Url);
        Assert.Equal("US Scott 65 used", items[0].Title);
        Assert.Equal("$12.50", items[0].Price);
    }

    [Fact]
    public void Image_link_and_title_link_to_the_same_listing_become_one_item()
    {
        var html = "<div><a href='/item/7'><img alt='thumb'></a><a href='/item/7?x=1'>US Scott 65 very fine used</a></div>";
        var item = Assert.Single(ListingExtractor.Extract(html, Page, ConfigValidator.CompileItemPattern(@"^/item/\d+")));
        Assert.Equal("US Scott 65 very fine used", item.Title);
    }

    [Fact]
    public void Query_parameter_identity_ignores_other_parameters()
    {
        var pattern = ConfigValidator.CompileItemPattern(LinkShape.PatternFor(new Uri("https://shop.test/item.php?id=55"))!);
        var a = ListingExtractor.ItemKeyFor(new Uri("https://shop.test/item.php?id=55&utm=1"), pattern);
        var b = ListingExtractor.ItemKeyFor(new Uri("https://shop.test/item.php?sort=2&id=55"), pattern);
        Assert.NotNull(a);
        Assert.Equal(a, b);
        Assert.Null(ListingExtractor.ItemKeyFor(new Uri("https://shop.test/other.php?id=55"), pattern));
    }

    [Fact]
    public void Non_web_links_are_ignored()
    {
        var html = "<a href='javascript:void(0)'>x</a><a href='mailto:a@b.c'>y</a>";
        Assert.Empty(ListingExtractor.Extract(html, Page, ConfigValidator.CompileItemPattern(".")));
    }
}

public class LinkShapeTests
{
    [Theory]
    [InlineData("https://x.test/itm/123456?hash=1", @"^/itm/\d+(?=[/?#]|$)")]
    [InlineData("https://x.test/products/us-scott-65-used", @"^/products/[^/?#]+(?=[/?#]|$)")]
    [InlineData("https://x.test/listing/some-long-title-here/998", @"^/listing/[^/?#]+/\d+(?=[/?#]|$)")]
    public void Generalises_variable_segments(string url, string expected) =>
        Assert.Equal(expected, LinkShape.PatternFor(new Uri(url)));

    [Theory]
    [InlineData("https://x.test/about")]
    [InlineData("https://x.test/")]
    [InlineData("https://x.test/contact?lang=en")]
    public void Fixed_addresses_have_no_pattern(string url) => Assert.Null(LinkShape.PatternFor(new Uri(url)));
}

public class RobotsRulesTests
{
    private const string Text = "User-agent: Googlebot\nDisallow: /\n\nUser-agent: *\nDisallow: /search\nAllow: /search/help\nDisallow: /*.json$\n";

    [Theory]
    [InlineData("/search?q=x", false)]
    [InlineData("/search/help", true)]
    [InlineData("/products/a", true)]
    [InlineData("/data/x.json", false)]
    [InlineData("/data/x.json?y", true)]
    public void Applies_the_wildcard_group(string path, bool allowed) =>
        Assert.Equal(allowed, RobotsRules.Parse(Text).IsAllowed(path));

    [Fact]
    public void Empty_file_allows_everything() => Assert.True(RobotsRules.Parse("").IsAllowed("/search"));
}

public class SearchRunnerTests
{
    private const string SearchUrl = "https://shop.test/search?q=US%20Scott%2065";

    [Fact]
    public async Task Keeps_only_listings_whose_title_mentions_the_number()
    {
        var fetcher = new FakeFetcher().Add(SearchUrl, Make.ResultsPage((1, "US Scott 65 used"), (2, "US Scott 650 mint")));
        var outcome = await new SearchRunner(fetcher, Make.FastSettings).SearchPairAsync(Make.Site(), Make.Stamp("65"), default);

        Assert.True(outcome.Success);
        Assert.Equal("shop.test/item/1", Assert.Single(outcome.Items).ItemKey);
    }

    [Fact]
    public async Task A_lettered_number_is_searched_for_exactly_as_listed()
    {
        const string own = "https://shop.test/search?q=US%20Scott%204546g";
        var fetcher = new FakeFetcher().Add(own, Make.ResultsPage(
            (1, "US Scott 4546g Raymond Loewy single"), (2, "US Scott 4546 Industrial Design pane of 12"), (3, "US Scott 4546a-4546l set incl 4546g")));

        var outcome = await new SearchRunner(fetcher, Make.FastSettings).SearchPairAsync(Make.Site(), Make.Stamp("4546g"), default);

        // Only titles that name 4546g itself; the number without its letter is not asked for or kept.
        Assert.Equal(new[] { "shop.test/item/1", "shop.test/item/3" }, outcome.Items.Select(i => i.ItemKey));
        Assert.Equal(new[] { own }, fetcher.Requested);
    }

    [Fact]
    public async Task Http_error_is_a_failure_not_an_empty_result()
    {
        var fetcher = new FakeFetcher().Add(SearchUrl, "Forbidden", 403);
        var outcome = await new SearchRunner(fetcher, Make.FastSettings).SearchPairAsync(Make.Site(), Make.Stamp("65"), default);
        Assert.False(outcome.Success);
        Assert.Contains("403", outcome.Error);
    }

    [Fact]
    public async Task Bot_check_page_is_a_failure_not_an_empty_result()
    {
        var fetcher = new FakeFetcher().Add(SearchUrl, "<html><body>Please verify you are human</body></html>");
        var outcome = await new SearchRunner(fetcher, Make.FastSettings).SearchPairAsync(Make.Site(), Make.Stamp("65"), default);
        Assert.False(outcome.Success);
    }

    [Fact]
    public async Task Paged_search_stops_when_a_page_repeats()
    {
        var site = Make.Site();
        site.SearchUrlTemplate = "https://shop.test/search?q={query}&page={page}";
        site.MaxPages = 5;
        var fetcher = new FakeFetcher()
            .Add(SearchUrl + "&page=1", Make.ResultsPage((1, "Scott 65 a")))
            .Add(SearchUrl + "&page=2", Make.ResultsPage((2, "Scott 65 b")))
            .Add(SearchUrl + "&page=3", Make.ResultsPage((2, "Scott 65 b")));

        var outcome = await new SearchRunner(fetcher, Make.FastSettings).SearchPairAsync(site, Make.Stamp("65"), default);

        Assert.Equal(2, outcome.Items.Count);
        Assert.Equal(3, fetcher.Requested.Count);
    }

    [Fact]
    public async Task Stops_asking_a_site_that_keeps_failing_and_skips_disabled_sites()
    {
        var disabled = Make.Site("Off");
        disabled.Enabled = false;
        var fetcher = new FakeFetcher();
        var wanted = new[] { Make.Stamp("1"), Make.Stamp("2"), Make.Stamp("3"), Make.Stamp("4") };

        var outcomes = await new SearchRunner(fetcher, Make.FastSettings)
            .RunAsync(new[] { Make.Site(), disabled }, wanted, null, default);

        Assert.Equal(4, outcomes.Count);
        Assert.All(outcomes, o => Assert.False(o.Success));
        Assert.Equal(Make.FastSettings.MaxFailuresPerSite, fetcher.Requested.Count);
    }
}

public class SiteResearcherTests
{
    private const string Home = "<html><body><a href='/about'>About</a><a href='/item/1'>Featured item</a>" +
                                "<form action='/search' method='get'><input type='hidden' name='type' value='product'>" +
                                "<input type='search' name='q'></form></body></html>";
    private const string SearchUrl = "https://www.shop.test/search?type=product&q=US%20Scott%2065";

    private static Task<ResearchReport> Research(FakeFetcher fetcher, string input = "shop.test") =>
        new SiteResearcher(fetcher, Make.FastSettings).ResearchAsync(input, Make.Stamp("65"), default);

    [Fact]
    public async Task Finds_search_form_and_listing_pattern()
    {
        var fetcher = new FakeFetcher()
            .Add("https://shop.test/", Home)
            .Add(SearchUrl.Replace("www.", ""), Make.ResultsPage((101, "US Scott 65 used"), (102, "US Scott 65 mint"), (103, "US Scott 73")));

        var report = await Research(fetcher);

        Assert.True(report.ReadyToUse);
        Assert.Equal("shop.test", report.Proposal.Name);
        Assert.Equal("https://shop.test/search?type=product&q={query}", report.Proposal.SearchUrlTemplate);
        Assert.Equal(@"^/item/\d+(?=[/?#]|$)", report.Proposal.ItemLinkPattern);
        Assert.False(report.Proposal.Enabled);
        Assert.Contains("HOW TO PROCEED", report.Text);
        Assert.Empty(ConfigValidator.ValidateSite(report.Proposal));
    }

    [Fact]
    public async Task Respects_robots_txt_and_does_not_fetch_a_disallowed_search()
    {
        var fetcher = new FakeFetcher()
            .Add("https://shop.test/", Home)
            .Add("https://shop.test/robots.txt", "User-agent: *\nDisallow: /search\n");

        var report = await Research(fetcher);

        Assert.False(report.ReadyToUse);
        Assert.Contains("robots.txt", report.Text);
        Assert.DoesNotContain(fetcher.Requested, url => url.Contains("/search"));
    }

    [Fact]
    public async Task Refused_site_is_reported_as_refused()
    {
        var report = await Research(new FakeFetcher().Add("https://shop.test/", "no", 403));
        Assert.False(report.ReadyToUse);
        Assert.Contains("refuses automated visitors", report.Text);
        Assert.Equal("", report.Proposal.SearchUrlTemplate);
    }

    [Fact]
    public async Task Bare_name_is_expanded_and_the_guess_is_stated()
    {
        var fetcher = new FakeFetcher();
        var report = await Research(fetcher, "Some Shop");
        Assert.Equal("https://www.someshop.com/", fetcher.Requested[0]);
        Assert.Contains("guessed www.someshop.com", report.Text);
    }
}

public class ConfigAndStoreTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "StampFinderTests_" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_home)) Directory.Delete(_home, recursive: true);
    }

    [Fact]
    public void Missing_files_load_as_valid_defaults()
    {
        var store = new DataStore(_home);
        Assert.Empty(ConfigValidator.Validate(store.LoadConfig()));
        Assert.Empty(store.LoadResults().Listings);
    }

    [Fact]
    public void Config_and_results_round_trip_and_keep_a_backup()
    {
        var store = new DataStore(_home);
        var config = Make.Config("65", "C3a");
        store.SaveConfig(config);
        store.SaveConfig(config);
        var results = ResultMerger.Merge(new ResultsFile(), new[] { Make.Ok("US 65", "1") }, config, Make.T1).Results;
        store.SaveResults(results);

        var loaded = store.LoadConfig();
        Assert.Equal(new[] { "US 65", "US C3A" }, loaded.Wanted.Select(w => w.Key));
        Assert.Equal(@"^/item/\d+", loaded.Sites.Single().ItemLinkPattern);
        Assert.True(File.Exists(store.ConfigPath + ".bak"));
        Assert.True(store.LoadResults().Listings.Single().IsNew);
        Assert.True(store.LoadResults().SiteStatus.ContainsKey("shop"));
    }

    [Fact]
    public void Corrupt_config_fails_loudly_and_is_not_overwritten()
    {
        var store = new DataStore(_home);
        File.WriteAllText(store.ConfigPath, "{ not json");
        Assert.Throws<InvalidDataException>(() => store.LoadConfig());
        Assert.Equal("{ not json", File.ReadAllText(store.ConfigPath));
    }

    [Fact]
    public void Invalid_config_is_refused_on_save()
    {
        var store = new DataStore(_home);
        var config = Make.Config("65", "65");
        Assert.Throws<InvalidDataException>(() => store.SaveConfig(config));
        Assert.False(File.Exists(store.ConfigPath));
    }

    [Fact]
    public void Site_validation_catches_bad_values()
    {
        var site = Make.Site();
        site.SearchUrlTemplate = "ftp://shop.test/{query}";
        site.ItemLinkPattern = "([";
        site.MaxPages = 0;
        Assert.Equal(3, ConfigValidator.ValidateSite(site).Count);

        var unfinished = new SiteConfig { Name = "Later", Enabled = true };
        Assert.Contains(ConfigValidator.ValidateSite(unfinished), e => e.Contains("cannot be enabled"));
        unfinished.Enabled = false;
        Assert.Empty(ConfigValidator.ValidateSite(unfinished));
    }
}

internal sealed class FakeEbay : HttpMessageHandler, IEbayCredentialSource
{
    public EbayCredentials? Credentials { get; set; } = new("app-id", "cert-secret");
    public List<HttpRequestMessage> Requests { get; } = new();
    public Queue<(System.Net.HttpStatusCode Status, string Body)> SearchAnswers { get; } = new();
    public System.Net.HttpStatusCode TokenStatus { get; set; } = System.Net.HttpStatusCode.OK;
    public int TokenRequests => Requests.Count(r => r.Method == HttpMethod.Post);

    public EbayCredentials? Get() => Credentials;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        lock (Requests) Requests.Add(request);
        if (request.Method == HttpMethod.Post)
        {
            var body = TokenStatus == System.Net.HttpStatusCode.OK
                ? "{\"access_token\":\"tok" + TokenRequests + "\",\"expires_in\":7200,\"token_type\":\"Application Access Token\"}"
                : "{\"error\":\"invalid_client\",\"error_description\":\"client authentication failed\"}";
            return Task.FromResult(new HttpResponseMessage(TokenStatus) { Content = new StringContent(body) });
        }
        (System.Net.HttpStatusCode status, string json) answer;
        lock (SearchAnswers) answer = SearchAnswers.Dequeue();
        var (status, json) = answer;
        return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json) });
    }

    public static string Page(bool hasNext, params (string Id, string Title)[] items) =>
        "{\"total\":" + items.Length + (hasNext ? ",\"next\":\"https://api.ebay.com/next\"" : "") + ",\"itemSummaries\":[" +
        string.Join(",", items.Select(i =>
            "{\"itemId\":\"v1|" + i.Id + "|0\",\"legacyItemId\":\"" + i.Id + "\",\"title\":\"" + i.Title + "\"," +
            "\"price\":{\"value\":\"12.50\",\"currency\":\"USD\"},\"itemWebUrl\":\"https://www.ebay.com/itm/" + i.Id + "\"}")) + "]}";
}

public class EbayClientTests
{
    private static readonly System.Net.HttpStatusCode Ok = System.Net.HttpStatusCode.OK;

    private static SiteConfig EbaySite() => new()
    {
        Name = "ebay.com", Access = AccessMode.EbayApi, EbayMarketplaceId = "EBAY_US",
        QueryFormat = "{country} Scott {number}", Enabled = true,
    };

    [Fact]
    public async Task Search_sends_token_marketplace_and_query_and_maps_items_with_links()
    {
        var fake = new FakeEbay();
        fake.SearchAnswers.Enqueue((Ok, FakeEbay.Page(false, ("111", "US Scott 65 used"), ("222", "US Scott 650"))));
        using var client = new EbayClient(Make.FastSettings, fake, fake);

        var outcome = await new SearchRunner(new SiteAccess(new FakeFetcher(), null, client), Make.FastSettings)
            .SearchPairAsync(EbaySite(), Make.Stamp("65"), default);

        Assert.True(outcome.Success, outcome.Error);
        var item = Assert.Single(outcome.Items);
        Assert.Equal("ebay/111", item.ItemKey);
        Assert.Equal("https://www.ebay.com/itm/111", item.Url);
        Assert.Equal("12.50 USD", item.Price);

        var token = fake.Requests[0];
        Assert.Equal(Make.FastSettings.EbayTokenUrl, token.RequestUri!.AbsoluteUri);
        Assert.Equal("Basic", token.Headers.Authorization!.Scheme);
        Assert.Equal("app-id:cert-secret", System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(token.Headers.Authorization.Parameter!)));

        var search = fake.Requests[1];
        Assert.StartsWith(Make.FastSettings.EbaySearchUrl + "?q=US%20Scott%2065&limit=200&offset=0", search.RequestUri!.AbsoluteUri);
        Assert.Equal("tok1", search.Headers.Authorization!.Parameter);
        Assert.Equal("EBAY_US", search.Headers.GetValues("X-EBAY-C-MARKETPLACE-ID").Single());
    }

    [Fact]
    public async Task Token_is_reused_and_pages_follow_next_up_to_max_pages()
    {
        var fake = new FakeEbay();
        fake.SearchAnswers.Enqueue((Ok, FakeEbay.Page(true, ("1", "Scott 65 a"))));
        fake.SearchAnswers.Enqueue((Ok, FakeEbay.Page(true, ("2", "Scott 65 b"))));
        using var client = new EbayClient(Make.FastSettings, fake, fake);

        var result = await client.SearchAsync("Scott 65", "EBAY_US", "260", 2, default);

        Assert.True(result.Ok, result.Error);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(1, fake.TokenRequests);
        Assert.Contains("offset=200", fake.Requests[2].RequestUri!.Query);
        Assert.Contains("category_ids=260", fake.Requests[2].RequestUri!.Query);
    }

    [Fact]
    public async Task No_matches_is_success_with_no_items()
    {
        var fake = new FakeEbay();
        fake.SearchAnswers.Enqueue((Ok, "{\"total\":0}"));
        using var client = new EbayClient(Make.FastSettings, fake, fake);
        var result = await client.SearchAsync("Scott 65", "EBAY_US", "", 1, default);
        Assert.True(result.Ok);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Expired_token_is_refreshed_once()
    {
        var fake = new FakeEbay();
        fake.SearchAnswers.Enqueue((System.Net.HttpStatusCode.Unauthorized, "{\"errors\":[{\"errorId\":1001,\"message\":\"Invalid access token\"}]}"));
        fake.SearchAnswers.Enqueue((Ok, FakeEbay.Page(false, ("1", "Scott 65"))));
        using var client = new EbayClient(Make.FastSettings, fake, fake);

        var result = await client.SearchAsync("Scott 65", "EBAY_US", "", 1, default);

        Assert.True(result.Ok, result.Error);
        Assert.Equal(2, fake.TokenRequests);
    }

    [Fact]
    public async Task Missing_or_rejected_keys_and_api_errors_are_failures_without_leaking_the_secret()
    {
        var none = new FakeEbay { Credentials = null };
        using (var client = new EbayClient(Make.FastSettings, none, none))
            Assert.Equal(EbayClient.NoKeysMessage, (await client.SearchAsync("x", "EBAY_US", "", 1, default)).Error);

        var rejected = new FakeEbay { TokenStatus = System.Net.HttpStatusCode.Unauthorized };
        using (var client = new EbayClient(Make.FastSettings, rejected, rejected))
        {
            var result = await client.SearchAsync("x", "EBAY_US", "", 1, default);
            Assert.False(result.Ok);
            Assert.Contains("client authentication failed", result.Error);
            Assert.DoesNotContain("cert-secret", result.Error);
        }

        var broken = new FakeEbay();
        broken.SearchAnswers.Enqueue((System.Net.HttpStatusCode.InternalServerError, "{\"errors\":[{\"errorId\":12000,\"message\":\"m\",\"longMessage\":\"There was a problem with an eBay internal system\"}]}"));
        using (var client = new EbayClient(Make.FastSettings, broken, broken))
            Assert.Contains("internal system", (await client.SearchAsync("x", "EBAY_US", "", 1, default)).Error);
    }

    [Fact]
    public async Task Items_without_a_listing_link_are_dropped()
    {
        var fake = new FakeEbay();
        fake.SearchAnswers.Enqueue((Ok, "{\"itemSummaries\":[{\"legacyItemId\":\"9\",\"title\":\"Scott 65\"}]}"));
        using var client = new EbayClient(Make.FastSettings, fake, fake);
        Assert.Empty((await client.SearchAsync("Scott 65", "EBAY_US", "", 1, default)).Items);
    }
}

public class AccessModeTests
{
    private const string Home = "<html><body><form action='/search'><input type='search' name='q'></form></body></html>";
    private const string SearchUrl = "https://shop.test/search?q=US%20Scott%2065";

    [Fact]
    public async Task Research_falls_back_to_the_browser_when_a_plain_request_is_refused()
    {
        var plain = new FakeFetcher().Add("https://shop.test/", "no", 403);
        var browser = new FakeFetcher()
            .Add("https://shop.test/", Home)
            .Add("https://shop.test/robots.txt", "<html><body><pre>User-agent: *\nDisallow: /cart\n</pre></body></html>")
            .Add(SearchUrl, Make.ResultsPage((101, "US Scott 65 used"), (102, "US Scott 65 mint")));

        var report = await new SiteResearcher(new SiteAccess(plain, browser), Make.FastSettings)
            .ResearchAsync("shop.test", Make.Stamp("65"), default);

        Assert.True(report.ReadyToUse, report.Text);
        Assert.Equal(AccessMode.Browser, report.Proposal.Access);
        Assert.Contains("built-in browser", report.Text);
        Assert.Contains("Read robots.txt", report.Text);
    }

    [Fact]
    public async Task Browser_pass_still_respects_robots_txt()
    {
        var plain = new FakeFetcher().Add("https://shop.test/", "no", 403);
        var browser = new FakeFetcher()
            .Add("https://shop.test/", Home)
            .Add("https://shop.test/robots.txt", "<html><body><pre>User-agent: *\nDisallow: /search\n</pre></body></html>");

        var report = await new SiteResearcher(new SiteAccess(plain, browser), Make.FastSettings)
            .ResearchAsync("shop.test", Make.Stamp("65"), default);

        Assert.False(report.ReadyToUse);
        Assert.DoesNotContain(browser.Requested, url => url.Contains("/search"));
    }

    [Fact]
    public async Task Ebay_is_sent_to_the_api_with_key_instructions_and_never_fetched_as_a_page()
    {
        var plain = new FakeFetcher();
        var report = await new SiteResearcher(new SiteAccess(plain, plain), Make.FastSettings)
            .ResearchAsync("ebay.co.uk", Make.Stamp("65"), default);

        Assert.False(report.ReadyToUse);
        Assert.Equal(AccessMode.EbayApi, report.Proposal.Access);
        Assert.Equal("EBAY_GB", report.Proposal.EbayMarketplaceId);
        Assert.Contains("eBay API Keys", report.Text);
        Assert.Empty(plain.Requested);
        Assert.Empty(ConfigValidator.ValidateSite(report.Proposal));
    }

    [Fact]
    public async Task Ebay_research_runs_a_test_search_when_keys_are_stored()
    {
        var fake = new FakeEbay();
        fake.SearchAnswers.Enqueue((System.Net.HttpStatusCode.OK, FakeEbay.Page(false, ("111", "US Scott 65 used"))));
        using var client = new EbayClient(Make.FastSettings, fake, fake);

        var report = await new SiteResearcher(new SiteAccess(new FakeFetcher(), null, client), Make.FastSettings)
            .ResearchAsync("ebay", Make.Stamp("65"), default);

        Assert.True(report.ReadyToUse, report.Text);
        Assert.Equal("EBAY_US", report.Proposal.EbayMarketplaceId);
        Assert.Contains("US Scott 65 used", report.Text);
    }

    [Fact]
    public void Access_mode_round_trips_as_text_and_old_config_defaults_to_plain()
    {
        var home = Path.Combine(Path.GetTempPath(), "StampFinderTests_" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new DataStore(home);
            var config = Make.Config("65");
            config.Sites.Add(new SiteConfig { Name = "ebay.com", Access = AccessMode.EbayApi, EbayMarketplaceId = "EBAY_US", QueryFormat = "{number}", Enabled = true });
            store.SaveConfig(config);

            Assert.Contains("\"Access\": \"EbayApi\"", File.ReadAllText(store.ConfigPath));
            var loaded = store.LoadConfig();
            Assert.Equal(AccessMode.EbayApi, loaded.Sites[1].Access);
            Assert.True(loaded.Sites[1].IsSearchable);

            File.WriteAllText(store.ConfigPath, "{\"Sites\":[{\"Name\":\"Old\",\"SearchUrlTemplate\":\"https://o.test/?q={query}\",\"QueryFormat\":\"{number}\",\"ItemLinkPattern\":\"^/i/\"}]}");
            Assert.Equal(AccessMode.Http, store.LoadConfig().Sites.Single().Access);
        }
        finally
        {
            Directory.Delete(home, recursive: true);
        }
    }

    [Fact]
    public void Listings_without_a_web_link_are_never_stored_and_are_pruned()
    {
        var config = Make.Config("65");
        var outcome = new PairOutcome
        {
            Site = "Shop", WantedKey = "US 65", Success = true,
            Items = new[] { new FoundItem("a", "https://shop.test/item/1", "Scott 65", ""), new FoundItem("b", "", "Scott 65", ""), new FoundItem("c", "javascript:void(0)", "Scott 65", "") },
        };
        var merged = ResultMerger.Merge(new ResultsFile(), new[] { outcome }, config, Make.T1).Results;
        Assert.Equal("a", Assert.Single(merged.Listings).ItemKey);

        merged.Listings.Add(new Listing { Site = "Shop", WantedKey = "US 65", ItemKey = "old", Url = "" });
        Assert.Equal(1, ResultMerger.Prune(merged, config));
    }
}

public class CardExtractionTests
{
    [Fact]
    public void Link_wrapping_a_whole_card_yields_the_marked_title_and_marked_price()
    {
        var html = "<a href='/listing/us-stamps-65-mint/76742342' class='tile'><div class='tile__image'></div>" +
                   "<div class='tile__title'> US Stamps # 65 Mint OG H CV. $125 LOT #13759 </div>" +
                   "<div class='tile__price-row'><h4 class='tile__price'><span> $2.64 </span></h4></div>" +
                   "<div class='tile__shipping'><span> +$1.99 shipping </span></div></a>";
        var pattern = ConfigValidator.CompileItemPattern(@"^/listing/[^/?#]+/\d+");

        var item = Assert.Single(ListingExtractor.Extract(html, new Uri("https://m.test/search?q=x"), pattern));

        Assert.Equal("US Stamps # 65 Mint OG H CV. $125 LOT #13759", item.Title);
        Assert.Equal("$2.64", item.Price);
        Assert.Equal("https://m.test/listing/us-stamps-65-mint/76742342", item.Url);
    }

    [Fact]
    public void Unmarked_price_skips_amounts_inside_the_title()
    {
        var html = "<div><a href='/item/5'>Scott 65 mint, catalogue $125</a><span>Buy now $9.00</span></div>";
        var item = Assert.Single(ListingExtractor.Extract(html, new Uri("https://m.test/"), ConfigValidator.CompileItemPattern(@"^/item/\d+")));
        Assert.Equal("$9.00", item.Price);
    }
}

public class WantedIncludeTests
{
    [Fact]
    public async Task Excluded_stamps_are_not_searched_and_a_finished_search_drops_their_listings()
    {
        var config = Make.Config("65", "73");
        var before = ResultMerger.Merge(new ResultsFile(),
            new[] { Make.Ok("US 65", "1"), Make.Ok("US 73", "9") }, config, Make.T1).Results;

        config.Wanted[1].Include = false;
        var fetcher = new FakeFetcher().Add("https://shop.test/search?q=US%20Scott%2065", Make.ResultsPage((1, "US Scott 65 used")));
        var outcomes = await new SearchRunner(fetcher, Make.FastSettings).RunAsync(config.Sites, config.Wanted, null, default);

        Assert.Equal("US 65", Assert.Single(outcomes).WantedKey);
        Assert.Single(fetcher.Requested);

        var after = ResultMerger.Merge(before, outcomes, config, Make.T2).Results;
        Assert.Equal("US 65", Assert.Single(after.Listings).WantedKey);
    }

    [Fact]
    public void Stamps_saved_before_the_tick_box_existed_are_included()
    {
        var home = Path.Combine(Path.GetTempPath(), "StampFinderTests_" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new DataStore(home);
            File.WriteAllText(store.ConfigPath, "{\"Wanted\":[{\"Country\":\"US\",\"Number\":\"65\"}]}");
            Assert.True(store.LoadConfig().Wanted.Single().Include);

            var config = Make.Config("65");
            config.Wanted[0].Include = false;
            store.SaveConfig(config);
            Assert.False(store.LoadConfig().Wanted.Single().Include);
        }
        finally
        {
            Directory.Delete(home, recursive: true);
        }
    }

    [Fact]
    public void Picture_address_is_built_from_the_settings()
    {
        var settings = new AppSettings();
        var address = SearchUrlBuilder.Build(settings.StampPictureUrlTemplate, settings.StampPictureQueryFormat, Make.Stamp("C3a"));
        Assert.Equal("https://www.bing.com/images/search?q=US%20Scott%20C3a%20stamp", address.AbsoluteUri);
        Assert.Empty(ConfigValidator.ValidateSettings(settings));
    }

    private const string CatalogPage = @"
        <html><body><ul class=""productGrid"">
          <li class=""product""><article class=""card"">
            <figure class=""card-figure""><a href=""/65b-1861-3c-washington-laid-paper/"" class=""card-figure__link"">
              <img src=""https://cdn.example/images/stencil/640w/new-image-coming-soon.jpg"" alt=""65 - placeholder only""></a></figure></article></li>
          <li class=""product""><article class=""card"">
            <figure class=""card-figure""><a href=""/65-e15h-essay/""><img src=""https://cdn.example/640w/essay.jpg"" alt=""65-E15h - 1861 3c Essay""></a></figure></article></li>
          <li class=""product""><article class=""card"">
            <figure class=""card-figure""><a href=""/765-farley/""><img src=""https://cdn.example/640w/765.jpg"" alt=""765 - 1935 Farley""></a></figure></article></li>
          <li class=""product""><article class=""card"">
            <figure class=""card-figure""><a href=""/65-1861-62-3c-washington-rose-perf-12/"">
              <img src=""https://cdn.example/640w/products/519/340546.jpg"" alt=""65 - 1861-62 3c Washington, Rose, Perf. 12""></a></figure>
            <h3 class=""card-title""><a href=""/65-1861-62-3c-washington-rose-perf-12/"">65 - 1861-62 3c Washington</a></h3></article></li>
          <li class=""product""><article class=""card"">
            <div class=""wrap""><img data-src=""/img/c3a.jpg"" src=""data:image/gif;base64,AAAA"" alt=""c3a - Inverted Jenny""></div>
            <a href=""/c3a-jenny/"">details</a></article></li>
        </ul></body></html>
        ";

    private static readonly Uri CatalogUri = new("https://catalog.example/shop/?search_query=65");

    [Fact]
    public void Catalog_picture_is_the_one_captioned_with_exactly_the_wanted_number()
    {
        var found = CatalogPictureFinder.Find(CatalogPage, CatalogUri, "65", new AppSettings());
        Assert.NotNull(found);
        Assert.Equal("65 - 1861-62 3c Washington, Rose, Perf. 12", found!.Title);
        Assert.Equal("https://cdn.example/640w/products/519/340546.jpg", found.ImageUrl);
        Assert.Equal("https://catalog.example/65-1861-62-3c-washington-rose-perf-12/", found.PageUrl);
    }

    [Fact]
    public void Catalog_picture_ignores_case_uses_lazy_sources_and_finds_a_link_beside_the_picture()
    {
        var found = CatalogPictureFinder.Find(CatalogPage, CatalogUri, "C3a", new AppSettings());
        Assert.NotNull(found);
        Assert.Equal("https://catalog.example/img/c3a.jpg", found!.ImageUrl);
        Assert.Equal("https://catalog.example/c3a-jenny/", found.PageUrl);
    }

    [Fact]
    public void Catalog_picture_is_not_found_for_varieties_placeholders_or_missing_numbers()
    {
        Assert.Null(CatalogPictureFinder.Find(CatalogPage, CatalogUri, "65b", new AppSettings()));
        Assert.Null(CatalogPictureFinder.Find(CatalogPage, CatalogUri, "5", new AppSettings()));
        Assert.Null(CatalogPictureFinder.Find(CatalogPage, CatalogUri, "66", new AppSettings()));
        Assert.Null(CatalogPictureFinder.Find("<html><body>Nothing here</body></html>", CatalogUri, "65", new AppSettings()));

        // With no placeholder markers configured, the stand-in picture is accepted like any other.
        var lax = new AppSettings { CatalogPicturePlaceholderMarkers = new() };
        Assert.Contains("coming-soon", CatalogPictureFinder.Find(CatalogPage, CatalogUri, "65", lax)!.ImageUrl);
    }

    [Fact]
    public void Catalog_picture_covers_only_the_configured_countries()
    {
        var settings = new AppSettings();
        Assert.True(CatalogPictureFinder.Covers(settings, new WantedStamp { Country = "us", Number = "65" }));
        Assert.False(CatalogPictureFinder.Covers(settings, new WantedStamp { Country = "Canada", Number = "65" }));
        var address = SearchUrlBuilder.Build(settings.CatalogPictureSearchUrlTemplate, settings.CatalogPictureQueryFormat, Make.Stamp("C3a"));
        Assert.Equal("https://www.mysticstamp.com/shop/?search_query=C3a", address.AbsoluteUri);

        settings.CatalogPictureSearchUrlTemplate = "https://www.mysticstamp.com/shop/";
        Assert.Contains(ConfigValidator.ValidateSettings(settings), e => e.Contains("CatalogPictureSearchUrlTemplate"));
    }

    private static readonly ListingClassifier Classifier = new(new AppSettings());

    [Theory]
    [InlineData("US Scott 65 collection of 40 used", ListingType.Collection)]
    [InlineData("Accumulation US 1861 issues incl. #65", ListingType.Collection)]
    [InlineData("BATCH of 3c rose Washington Scott 65", ListingType.Collection)]
    [InlineData("US #65 Lot of 12 used fancy cancels", ListingType.Quantity)]
    [InlineData("US stamps lots #65 #68 #73", ListingType.Collection)]
    [InlineData("Scott 65 used, from an old Stock Book", ListingType.Collection)]
    [InlineData("US Scott #1230-1260 Complete Set of 35, MNH", ListingType.Collection)]
    [InlineData("Lot 126 United States SC#65 3c Rose", ListingType.Individual)]
    [InlineData("LOT #36 US Scott 65 used", ListingType.Individual)]
    [InlineData("MOstamps - US #1173 Mint OG NH Grade 100 with PSE Cert - Lot # MO-5146 SMQ $160", ListingType.Individual)]
    [InlineData("MOstamps - US Scott #1173 XF-Sup Mint OG NH - Lot # HS-E152", ListingType.Individual)]
    [InlineData("US Scott 65 used Lot: A12", ListingType.Individual)]
    [InlineData("US Scott 65 used, lot no. 44", ListingType.Individual)]
    [InlineData("Lot of  8 - 4 cent Echo 1 stamps Scott #1173 MNH 1960", ListingType.Quantity)]
    [InlineData("US 65 nice lot, used", ListingType.Collection)]
    [InlineData("US Scott 65 3c rose Washington used F-VF", ListingType.Individual)]
    [InlineData("US 65 used, Lothrop Mass. cancel, collectible", ListingType.Individual)]
    [InlineData("1260 Amateur Radio, F/VF NH, STOCK PHOTO", ListingType.Individual)]
    [InlineData("1964 5c Amateur Radio - MNH Single Stamp from collection - Scott #1260", ListingType.Individual)]
    [InlineData("#1260 5c Amateur Radio Plate Block of 4", ListingType.PlateBlock)]
    [InlineData("Album Treasures U S Scott # 1260 5c Amateur Radio Plate Block Mint NH", ListingType.PlateBlock)]
    [InlineData("US 1260 PB MNH matched set", ListingType.PlateBlock)]
    [InlineData("United States Scott #1260 5c Amateur Radio Sheet Mint NH", ListingType.Sheet)]
    [InlineData("5 SHEETS US MINT SHEET SCOTT#1260 SHEET OF 50", ListingType.Sheet)]
    [InlineData("US Scott 1260 pair MNH", ListingType.Other)]
    [InlineData("US 1260 strip of 3 used", ListingType.Other)]
    [InlineData("US Scott 1260 MNH OG Block of Four", ListingType.Other)]
    [InlineData("1260 Amateur Radio, FDC Art Craft cachet", ListingType.FirstDayCover)]
    [InlineData("US 1260 First Day Cover plate block of 4", ListingType.FirstDayCover)]
    [InlineData("1960 US Commemorative Year Set Complete #1139-1173 MNH OG", ListingType.YearSet)]
    [InlineData("US, 1960 Full year set, Scott 1145-1173, 35 Stamps, MNH, OG", ListingType.YearSet)]
    [InlineData("US STAMPS 1960 YEAR COMPLETE SET, SCOTT # 1139-1173. OG., MNH.", ListingType.YearSet)]
    [InlineData("U.S. #1124-1173 mint NH 1959-1960 Commemorative year sets complete", ListingType.YearSet)]
    [InlineData("1964 U.S. Commemorative Mint Stamps Set SC#1242-1260 - Complete 19-Stamp Year", ListingType.YearSet)]
    [InlineData("1960 US Plate Block Year Set Complete #1139-1173 MNH OG 35 Plate Blocks", ListingType.YearSet)]
    [InlineData("US 65 Lunar New Year of the Rabbit single stamp", ListingType.Individual)]
    [InlineData("", ListingType.Individual)]
    public void Listing_type_comes_from_the_title(string title, ListingType expected)
    {
        Assert.Equal(expected, Classifier.Classify(title, "65").Type);
    }

    [Theory]
    [InlineData("US Stamp Scott #1230-1260, Commemoratives 1963-1964, Complete Set of 35", "1260", true)]
    [InlineData("U.S. PLATE BLOCKS - 1964 - SCOTT #1242/1260 - LOT OF 16 MNH", "1260", true)]
    [InlineData("US Scott 1242 - 1265 complete", "1260", true)]
    [InlineData("US Scott 1254 thru 1260 mint", "1260", true)]
    [InlineData("US Telegraph #16T99-16T103 complete", "16T101", true)]
    [InlineData("US airmail C1-6 used", "C3", true)]
    [InlineData("1964 Plate Block Set Complete #1242-60 16 Plate Blocks MNH", "1260", true)]
    [InlineData("PCBstamps US 1964 Commemoratives (1242-60) (19) MNH", "1260", true)]
    [InlineData("#1260 - 1964 5c Amateur Radio - MNH", "1260", false)]
    [InlineData("Scott 1260 - 5 cent - Amateur Radio - 1964 - MNH", "1260", false)]
    [InlineData("US Scott 65 - 1861 3c rose used", "65", false)]
    [InlineData("US Scott 1260 Amateur Radio 1963-1964 issue MNH", "1260", false)]
    [InlineData("US Scott 65 3c rose 1861-66 used", "65", false)]
    [InlineData("US Scott 1260 F/VF $1.50-2.00 value", "1260", false)]
    [InlineData("US Scott 1242-1250 mint", "1260", false)]
    [InlineData("US C1-C6 airmail", "3", false)]
    public void A_number_range_covering_the_wanted_stamp_is_a_collection_marked_as_a_range(string title, string wanted, bool range)
    {
        var traits = Classifier.Classify(title, wanted);
        Assert.Equal(range, traits.IsRange);
        Assert.Equal(range ? ListingType.Collection : ListingType.Individual, traits.Type);
    }

    [Theory]
    [InlineData("US Scott 1260 MNH OG", "", StampCondition.New)]
    [InlineData("US Scott 1260 Mint never hinged", "", StampCondition.New)]
    [InlineData("US Scott 1260 unused no gum", "", StampCondition.New)]
    [InlineData("US Scott 65 used fancy cancel", "", StampCondition.Used)]
    [InlineData("(5) STAMPS - US SCOTT 1260 5 CENT 1964 USED", "", StampCondition.Used)]
    [InlineData("US Scott 1260 Amateur Radio 5c", "", StampCondition.Unspecified)]
    [InlineData("US 1260 mint and used pair", "", StampCondition.Unspecified)]
    [InlineData("US Scott 1260 Amateur Radio 5c", "1941-Now: Unused > Stamps > United States", StampCondition.New)]
    [InlineData("US Scott 1260 Amateur Radio 5c", "Used", StampCondition.Used)]
    [InlineData("US Scott 1260 Amateur Radio 5c", "Not Specified", StampCondition.Unspecified)]
    [InlineData("US Scott 1260 USED", "1941-Now: Unused > Stamps > United States", StampCondition.Used)]
    public void Condition_comes_from_the_title_then_from_the_website(string title, string source, StampCondition expected)
    {
        Assert.Equal(expected, Classifier.Classify(title, "1260", source, "").Condition);
    }

    [Theory]
    [InlineData("STAMP US SCOTT 1260 Amateur Radio 5 CENT 1964", "", "Collections, Lots > Stamps > United States", ListingType.Individual)]
    [InlineData("US SCOTT 1260 lot of 5", "", "1941-Now: Unused > Stamps > United States", ListingType.Quantity)]
    [InlineData("US Scott 1260 Amateur Radio", "", "Plate Blocks/Multiples > Stamps > United States", ListingType.PlateBlock)]
    [InlineData("US Scott 1260 Amateur Radio", "", "1981-90 > Stamps > United States > Covers > FDCs (1951-Now)", ListingType.FirstDayCover)]
    [InlineData("US Scott 1260 Amateur Radio", "First Day Cover", "", ListingType.FirstDayCover)]
    [InlineData("US Scott 1260 Amateur Radio", "Used", "Single", ListingType.Individual)]
    [InlineData("US Scott 1260 Block of Four", "", "Plate Blocks/Multiples > Stamps > United States", ListingType.Other)]
    public void Type_falls_back_to_what_the_website_says(string title, string sourceCondition, string sourceFormat, ListingType expected)
    {
        Assert.Equal(expected, Classifier.Classify(title, "1260", sourceCondition, sourceFormat).Type);
    }

    [Theory]
    [InlineData("2015 Topps Update Gold 1260/2015 Scott Van Slyke #US182", true)]
    [InlineData("1964 Baseball rookie card #1260", true)]
    [InlineData("United States Scott #1260 5c Amateur Radio Sheet Mint NH", false)]
    [InlineData("US Scott 1260 on postal card, first day", false)]
    public void Unwanted_listings_are_recognised(string title, bool expected)
    {
        Assert.Equal(expected, Classifier.IsExcluded(title));
        Assert.False(new ListingClassifier(new AppSettings { ExcludedListingWords = new() }).IsExcluded(title));
    }

    [Fact]
    public void Classifier_words_come_from_the_settings()
    {
        var settings = new AppSettings { GroupListingWords = new() { "hoard" }, PlateBlockWords = new(), MultipleListingWords = new() };
        var classifier = new ListingClassifier(settings);
        Assert.Equal(ListingType.Collection, classifier.Classify("US 65 hoard", "65").Type);
        Assert.Equal(ListingType.Individual, classifier.Classify("US 65 collection", "65").Type);
        Assert.Equal(ListingType.Individual, classifier.Classify("US 65 plate block", "65").Type);
        Assert.Empty(ConfigValidator.ValidateSettings(settings));

        settings.PageDataRoots = new() { "alert(1)" };
        settings.EbayKeysPageUrl = "not a url";
        var errors = ConfigValidator.ValidateSettings(settings);
        Assert.Contains(errors, e => e.Contains("PageDataRoots"));
        Assert.Contains(errors, e => e.Contains("EbayKeysPageUrl"));
    }

    [Fact]
    public void Seller_condition_and_format_are_read_from_the_page_data_block()
    {
        var html = Make.ResultsPage((1, "US Scott 65 used"), (2, "US Scott 65 mint"))
            + "<script type=\"application/json\" id=\"" + ListingExtractor.PageDataElementId + "\">"
            + "[{\"url\":\"https://shop.test/item/1?sponsored=1\",\"seller\":\"momen\",\"condition\":\"Used\",\"format\":\"Single\"},"
            + "{\"url\":\"/somewhere/else\",\"seller\":\"nobody\"}]</script>";
        var items = ListingExtractor.Extract(html, new Uri("https://shop.test/search?q=x"), new System.Text.RegularExpressions.Regex(Make.Site().ItemLinkPattern));

        var first = items.Single(i => i.Url.Contains("/item/1?"));
        Assert.Equal(("momen", "Used", "Single"), (first.Seller, first.Condition, first.Format));
        var second = items.Single(i => i.Url.Contains("/item/2?"));
        Assert.Equal(("", "", ""), (second.Seller, second.Condition, second.Format));

        var broken = Make.ResultsPage((1, "US Scott 65 used")) + "<script type=\"application/json\" id=\"" + ListingExtractor.PageDataElementId + "\">{not json</script>";
        Assert.Single(ListingExtractor.Extract(broken, new Uri("https://shop.test/search?q=x"), new System.Text.RegularExpressions.Regex(Make.Site().ItemLinkPattern)));
    }

    [Fact]
    public void Seller_and_source_details_are_kept_on_the_stored_listing()
    {
        var outcome = new PairOutcome
        {
            Site = "shop.test", WantedKey = "US 65", Success = true,
            Items = new[] { new FoundItem("k1", "https://shop.test/item/1", "US 65", "$1", "momen", "Used", "Single") },
        };
        var listing = Assert.Single(ResultMerger.Merge(new ResultsFile(), new[] { outcome }, Make.Config("65"), Make.T1).Results.Listings);
        Assert.Equal(("momen", "Used", "Single"), (listing.Seller, listing.SourceCondition, listing.SourceFormat));
    }

    [Fact]
    public void Sheet_words_leave_the_unwanted_list_once_and_the_ticked_boxes_are_remembered()
    {
        var home = Path.Combine(Path.GetTempPath(), "StampFinderTests_" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new DataStore(home);
            File.WriteAllText(store.ConfigPath,
                "{\"SchemaVersion\":1,\"Settings\":{\"ExcludedListingWords\":[\"sheet\",\"Sheetlet\",\"baseball\"],\"MultipleListingWords\":[\"pair\",\"sheet\"]}}");
            var config = store.LoadConfig();
            Assert.Equal(new[] { "baseball" }, config.Settings.ExcludedListingWords);
            Assert.Equal(new[] { "pair" }, config.Settings.MultipleListingWords);

            // Once upgraded, a sheet word the owner adds back is left alone.
            config.Settings.ExcludedListingWords.Add("sheet");
            store.SaveConfig(config);
            Assert.Contains("sheet", store.LoadConfig().Settings.ExcludedListingWords);

            Assert.DoesNotContain(ListingType.Sheet, store.LoadView().Types);
            Assert.DoesNotContain(ListingType.YearSet, store.LoadView().Types);
            store.SaveView(new ViewState { Conditions = new() { StampCondition.Used }, Types = new() { ListingType.Sheet }, KnownTypes = Enum.GetValues<ListingType>().ToList() });
            var view = store.LoadView();
            Assert.Equal(new[] { StampCondition.Used }, view.Conditions);
            Assert.Equal(new[] { ListingType.Sheet }, view.Types);

            File.WriteAllText(store.ViewPath, "{broken");
            Assert.Equal(3, store.LoadView().Conditions.Count);
        }
        finally
        {
            Directory.Delete(home, recursive: true);
        }
    }

    [Fact]
    public async Task Ebay_listings_carry_the_seller_and_the_category_as_condition_and_format()
    {
        var fake = new FakeEbay();
        fake.SearchAnswers.Enqueue((System.Net.HttpStatusCode.OK,
            "{\"itemSummaries\":[{\"legacyItemId\":\"9\",\"title\":\"US Scott 1260 Amateur Radio\",\"itemWebUrl\":\"https://www.ebay.com/itm/9\"," +
            "\"seller\":{\"username\":\"johnqq\",\"feedbackScore\":10}," +
            "\"categories\":[{\"categoryId\":\"1\",\"categoryName\":\"1941-Now: Unused\"},{\"categoryId\":\"260\",\"categoryName\":\"Stamps\"}]}," +
            "{\"legacyItemId\":\"10\",\"title\":\"Bare\",\"itemWebUrl\":\"https://www.ebay.com/itm/10\"}]}"));
        using var client = new EbayClient(new AppSettings(), fake, fake);
        var items = (await client.SearchAsync("US Scott 1260", "EBAY_US", "", 1, default)).Items;

        Assert.Equal(2, items.Count);
        Assert.Equal(("johnqq", "Stamps > 1941-Now: Unused", "Stamps > 1941-Now: Unused"), (items[0].Seller, items[0].Condition, items[0].Format));
        Assert.Equal(StampCondition.New, new ListingClassifier(new AppSettings()).Classify(items[0].Title, "1260", items[0].Condition, items[0].Format).Condition);
        Assert.Equal(("", "", ""), (items[1].Seller, items[1].Condition, items[1].Format));
    }

    private static PairOutcome Found(params (string Key, DateTime? Listed)[] items) => new()
    {
        Site = "Shop", WantedKey = "US 65", Success = true,
        Items = items.Select(i => new FoundItem(i.Key, "https://shop.test/item/" + i.Key, "Stamp " + i.Key, "$1", ListedUtc: i.Listed)).ToList(),
    };

    [Fact]
    public void Each_listing_gets_its_own_id_and_a_business_key_and_keeps_them_while_it_stays_listed()
    {
        var config = Make.Config("65");
        var day1 = new DateTime(2026, 12, 1, 15, 0, 0, DateTimeKind.Utc);
        var first = ResultMerger.Merge(new ResultsFile(), new[] { Found(("a", day1), ("b", null)) }, config, Make.T1).Results;

        Assert.Equal(new long[] { 1, 2 }, first.Listings.Select(l => l.Id));
        Assert.Equal(3, first.NextListingId);
        Assert.Equal("Shop|a|2026-12-01", first.Listings[0].BusinessKey);
        Assert.Equal("Shop|b|undated", first.Listings[1].BusinessKey);
        Assert.Equal(day1, first.Listings[0].ListedUtc);

        // Second search: a is still there, b is gone, c is new. b's Id is not handed to c.
        var second = ResultMerger.Merge(first, new[] { Found(("a", day1), ("c", null)) }, config, Make.T2);
        Assert.Equal((1, 1, 1, 0), (second.Added, second.Removed, second.Unchanged, second.Relisted));
        Assert.Equal(new long[] { 1, 3 }, second.Results.Listings.Select(l => l.Id).OrderBy(i => i));
        Assert.False(second.Results.Listings.Single(l => l.ItemKey == "a").IsNew);
    }

    [Fact]
    public void The_same_item_listed_again_on_a_later_day_is_a_new_listing_but_a_date_first_learned_is_not()
    {
        var config = Make.Config("65");
        var day1 = new DateTime(2026, 12, 1, 15, 0, 0, DateTimeKind.Utc);
        var first = ResultMerger.Merge(new ResultsFile(), new[] { Found(("a", day1), ("b", null)) }, config, Make.T1).Results;

        var later = day1.AddDays(9);
        var second = ResultMerger.Merge(first, new[] { Found(("a", later), ("b", later)) }, config, Make.T2);

        var a = second.Results.Listings.Single(l => l.ItemKey == "a");
        Assert.True(a.IsNew);
        Assert.Equal(3, a.Id);
        Assert.Equal(Make.T2, a.FirstSeenUtc);
        Assert.Equal("Shop|a|2026-12-10", a.BusinessKey);

        var b = second.Results.Listings.Single(l => l.ItemKey == "b");
        Assert.False(b.IsNew);
        Assert.Equal(2, b.Id);
        Assert.Equal(later, b.ListedUtc);
        Assert.Equal((1, 1, 1), (second.Added, second.Relisted, second.Unchanged));

        // A site that stops giving the date does not make the listing look new, and the date is kept.
        var third = ResultMerger.Merge(second.Results, new[] { Found(("a", null), ("b", null)) }, config, Make.T2.AddHours(1));
        Assert.Equal((0, 2), (third.Added, third.Unchanged));
        Assert.Equal(later, third.Results.Listings.Single(l => l.ItemKey == "a").ListedUtc);
    }

    [Fact]
    public void Results_saved_before_listings_had_ids_get_them_on_load()
    {
        var home = Path.Combine(Path.GetTempPath(), "StampFinderTests_" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new DataStore(home);
            File.WriteAllText(store.ResultsPath,
                "{\"SchemaVersion\":1,\"Listings\":[" +
                "{\"Site\":\"Shop\",\"WantedKey\":\"US 65\",\"ItemKey\":\"a\",\"Url\":\"https://shop.test/item/a\",\"FirstSeenUtc\":\"2026-12-01T00:00:00Z\",\"LastSeenUtc\":\"2026-12-02T00:00:00Z\"}," +
                "{\"Site\":\"Shop\",\"WantedKey\":\"US 65\",\"ItemKey\":\"b\",\"Url\":\"https://shop.test/item/b\"}]}");
            var results = store.LoadResults();
            Assert.Equal(new long[] { 1, 2 }, results.Listings.Select(l => l.Id));
            Assert.Equal("Shop|a|undated", results.Listings[0].BusinessKey);
            Assert.Equal(3, results.NextListingId);

            store.SaveResults(results);
            var again = store.LoadResults();
            Assert.Equal(new long[] { 1, 2 }, again.Listings.Select(l => l.Id));
            Assert.Equal(3, again.NextListingId);
        }
        finally
        {
            Directory.Delete(home, recursive: true);
        }
    }

    [Fact]
    public void Listed_filter_spans_whole_local_days_and_falls_back_to_the_day_first_seen()
    {
        var settings = new AppSettings();
        var today = new DateTime(2026, 12, 16);
        Listing On(DateTime localDay, bool known = true) => new()
        {
            ListedUtc = known ? localDay.AddHours(12).ToUniversalTime() : null,
            FirstSeenUtc = localDay.AddHours(12).ToUniversalTime(),
        };
        bool Shown(ListedWithin choice, Listing listing, DateTime? from = null, DateTime? to = null) =>
            ListedFilter.Shows(ListedFilter.Range(choice, today, settings, from, to), listing);

        Assert.True(Shown(ListedWithin.All, On(today.AddYears(-3))));
        Assert.True(Shown(ListedWithin.Today, On(today)));
        Assert.False(Shown(ListedWithin.Today, On(today.AddDays(-1))));
        Assert.True(Shown(ListedWithin.ThisWeek, On(today.AddDays(-6))));
        Assert.False(Shown(ListedWithin.ThisWeek, On(today.AddDays(-7))));
        Assert.True(Shown(ListedWithin.ThisMonth, On(today.AddDays(-29))));
        Assert.False(Shown(ListedWithin.ThisMonth, On(today.AddDays(-30))));
        Assert.True(Shown(ListedWithin.Today, On(today, known: false)));

        var from = today.AddDays(-10);
        var to = today.AddDays(-5);
        Assert.True(Shown(ListedWithin.Custom, On(from), from, to));
        Assert.True(Shown(ListedWithin.Custom, On(to), from, to));
        Assert.False(Shown(ListedWithin.Custom, On(today), from, to));
        Assert.True(Shown(ListedWithin.Custom, On(from.AddDays(1)), to, from));   // picked the wrong way round

        settings.ListedThisWeekDays = 0;
        Assert.Contains(ConfigValidator.ValidateSettings(settings), e => e.Contains("ListedThisWeekDays"));
    }

    [Fact]
    public async Task Listing_dates_are_read_from_ebay_and_from_page_data()
    {
        Assert.Equal(new DateTime(2026, 12, 6, 6, 11, 41, DateTimeKind.Utc), ListingExtractor.ParseListed("2026-12-06T01:11:41-05:00"));
        Assert.Equal(new DateTime(2026, 12, 10, 15, 3, 22, DateTimeKind.Utc), ListingExtractor.ParseListed("2026-12-10T15:03:22.000Z"));
        Assert.Null(ListingExtractor.ParseListed(""));
        Assert.Null(ListingExtractor.ParseListed("soon"));
        Assert.Null(ListingExtractor.ParseListed("1970-01-01T00:00:00Z"));

        var html = Make.ResultsPage((1, "US Scott 65 used"))
            + "<script type=\"application/json\" id=\"" + ListingExtractor.PageDataElementId + "\">"
            + "[{\"url\":\"https://shop.test/item/1\",\"listed\":\"2026-12-06T01:11:41-05:00\"}]</script>";
        var item = Assert.Single(ListingExtractor.Extract(html, new Uri("https://shop.test/search?q=x"), new System.Text.RegularExpressions.Regex(Make.Site().ItemLinkPattern)));
        Assert.Equal(new DateTime(2026, 12, 6, 6, 11, 41, DateTimeKind.Utc), item.ListedUtc);

        var fake = new FakeEbay();
        fake.SearchAnswers.Enqueue((System.Net.HttpStatusCode.OK,
            "{\"itemSummaries\":[{\"legacyItemId\":\"9\",\"title\":\"A\",\"itemWebUrl\":\"https://www.ebay.com/itm/9\",\"itemCreationDate\":\"2026-12-10T15:03:22.000Z\",\"itemOriginDate\":\"2026-11-01T00:00:00.000Z\"}," +
            "{\"legacyItemId\":\"10\",\"title\":\"B\",\"itemWebUrl\":\"https://www.ebay.com/itm/10\",\"itemOriginDate\":\"2026-11-01T00:00:00.000Z\"}," +
            "{\"legacyItemId\":\"11\",\"title\":\"C\",\"itemWebUrl\":\"https://www.ebay.com/itm/11\"}]}"));
        using var client = new EbayClient(new AppSettings(), fake, fake);
        var items = (await client.SearchAsync("x", "EBAY_US", "", 1, default)).Items;
        Assert.Equal(new DateTime(2026, 12, 10, 15, 3, 22, DateTimeKind.Utc), items[0].ListedUtc);
        Assert.Equal(new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), items[1].ListedUtc);
        Assert.Null(items[2].ListedUtc);
    }

    [Fact]
    public void Website_and_listed_choices_are_remembered()
    {
        var home = Path.Combine(Path.GetTempPath(), "StampFinderTests_" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new DataStore(home);
            Assert.Equal(ListedWithin.All, store.LoadView().Listed);
            Assert.Empty(store.LoadView().HiddenSites);
            store.SaveView(new ViewState { HiddenSites = new() { "ebay.com" }, Listed = ListedWithin.Custom, CustomFrom = new DateTime(2026, 12, 1), CustomTo = new DateTime(2026, 12, 5) });
            var view = store.LoadView();
            Assert.Equal(new[] { "ebay.com" }, view.HiddenSites);
            Assert.Equal((ListedWithin.Custom, new DateTime(2026, 12, 1), new DateTime(2026, 12, 5)), (view.Listed, view.CustomFrom!.Value, view.CustomTo!.Value));
        }
        finally
        {
            Directory.Delete(home, recursive: true);
        }
    }
}

public class QuantityTests
{
    private static readonly ListingClassifier Classifier = new(new AppSettings());

    [Theory]
    [InlineData("100 USED SCOTT #1173 COMMUNICATIONS FOR PEACE COLLECTION", "1173", 100)]   // the owner's own purchase
    [InlineData("United States 5c 1964 Amateur Radio Postage Stamp #1260 x 100 Singles", "1260", 100)]
    [InlineData("(5) STAMPS -  US SCOTT 1260 \"Amateur Radio\" 5 CENT 1964 USED", "1260", 5)]
    [InlineData("US Scott 1260 used x50", "1260", 50)]
    [InlineData("Bundle of 100 US #924 used off paper", "924", 100)]
    [InlineData("US 1173 Echo I 25 used copies", "1173", 25)]
    [InlineData("1,000 used stamps Scott 1260 wholesale", "1260", 1000)]
    [InlineData("United States 4 1/2c The Hermitage Postage Stamp #1037 Pack of 100", "1037", 100)]
    [InlineData("US Stamp Scott #O132, Official, $1, 1983, Lot of 14, Used, SCV$14.00", "O132", 14)]
    [InlineData("Lot of  8 - 4 cent Echo 1 stamps Scott #1173 MNH 1960", "1173", 8)]
    public void Copies_of_the_one_stamp_are_a_quantity(string title, string wanted, int copies)
    {
        var traits = Classifier.Classify(title, wanted);
        Assert.Equal((ListingType.Quantity, (int?)copies), (traits.Type, traits.Quantity));
    }

    [Theory]
    [InlineData("US Scott 1260 Amateur Radio used", "1260", ListingType.Individual)]
    [InlineData("924 MNH Telegraph Centennial", "924", ListingType.Individual)]                      // the number itself, not a count
    [InlineData("1964 used stamps US incl Scott 1260", "1260", ListingType.Individual)]              // a year
    [InlineData("Lot of 100 different US stamps incl #1260", "1260", ListingType.Collection)]        // a mix
    [InlineData("US Scott 1260 x 2 MNH", "1260", ListingType.Individual)]                            // too few to be a quantity
    [InlineData("Lot U.S Cancelled  37 Stamps 1963-1964 SCOTT #1230-1260 In Envelope", "1260", ListingType.Collection)]   // a run of numbers
    [InlineData("US #1260 Plate Block of 4 x 10 MNH", "1260", ListingType.PlateBlock)]
    [InlineData("US Scott 1260 Sheet of 50 MNH 5X SHEETS", "1260", ListingType.Sheet)]
    [InlineData("Nigeria 2X Scott#64c MNH 13X11 1/2 perf Variety", "64c", ListingType.Individual)]   // a perforation, not a count
    [InlineData("Lot 126 United States #65 used", "65", ListingType.Individual)]                     // a dealer's lot number
    [InlineData("US #65 used SCV $100 stamps", "65", ListingType.Individual)]                        // a catalogue value
    [InlineData("Togo 1975 - Flowers - Set of 6 Stamps - Scott #894-7, C242-3 - MNH", "7", ListingType.Collection)]   // a set is different stamps
    [InlineData("Japan 2018 Zoo Animals Pandas Complete Used Set of 10 Stamps 82Y Scott# 4221 a-j", "4221", ListingType.Collection)]
    [InlineData("AUSTRIA SCOTT #145 & 146 STAMPS CENSORED WW1 MILITARY POSTCARD 1917", "145", ListingType.Individual)]   // the second number, not a count
    [InlineData("Lot of 10 USA United States Mint Stamps Scott #'s 1225, 1229, 1267, 1288, 1288B+", "1225", ListingType.Collection)]
    [InlineData("US Scott # B1, B2, B3, B4, B5, B6 & B7 ( 7) Singles MNH", "B7", ListingType.Individual)]
    public void Other_listings_are_not(string title, string wanted, ListingType expected)
    {
        var traits = Classifier.Classify(title, wanted);
        Assert.Equal((expected, (int?)null), (traits.Type, traits.Quantity));
    }

    [Theory]
    [InlineData("$1.10", 100, "$0.011")]
    [InlineData("12.50 USD", 50, "0.25 USD")]
    [InlineData("US $1,250.00", 1000, "US $1.25")]
    [InlineData("", 10, "")]
    public void The_price_of_one_is_the_price_divided(string price, int copies, string expected) =>
        Assert.Equal(expected, PriceText.Each(price, copies));

    [Fact]
    public void A_type_added_later_starts_ticked_in_a_view_saved_before_it()
    {
        var saved = new ViewState { Types = new() { ListingType.Individual } };   // as saved before Quantity existed
        saved.AdmitNewTypes();
        Assert.Equal(new[] { ListingType.Individual, ListingType.Quantity }, saved.Types);

        saved.Types.Remove(ListingType.Quantity);   // the user unticks it
        saved.AdmitNewTypes();
        Assert.DoesNotContain(ListingType.Quantity, saved.Types);
    }
}

public class PriceTextTests
{
    [Theory]
    [InlineData("$5.65", 5.65)]
    [InlineData("US $1,250.00", 1250)]
    [InlineData("18", 18)]
    [InlineData("$0.99 to $4.50", 0.99)]
    public void Reads_the_first_amount(string text, double expected) =>
        Assert.Equal((decimal)expected, PriceText.Value(text));

    [Theory]
    [InlineData("")]
    [InlineData("Make offer")]
    public void No_amount_is_null(string text) => Assert.Null(PriceText.Value(text));
}

public class OwnedLabelTests
{
    private static ListingType TypeOf(string title) => new ListingClassifier(new AppSettings()).Classify(title, "1529").Type;

    [Theory]
    [InlineData("MCHs Collection_ US Scott #1529 [1974] Spaceman Frees Jammed Solar Panel~ 10¢")]
    [InlineData("Collection: US #1529 Skylab MNH")]
    [InlineData("US #1529 Skylab from my collection")]
    [InlineData("John's Collection US 1529 Skylab")]
    public void A_sellers_collection_heading_is_one_stamp(string title) => Assert.Equal(ListingType.Individual, TypeOf(title));

    [Theory]
    [InlineData("US Stamp Collection 1970s mint")]
    [InlineData("Collection of 50 US stamps incl 1529")]
    [InlineData("Dealer's lot of 20 different incl #1529")]
    [InlineData("Small collections US mint")]
    [InlineData("Germany collection with US 1529")]
    public void A_real_group_is_still_a_collection(string title) => Assert.Equal(ListingType.Collection, TypeOf(title));
}

public class EventCoverTests
{
    [Theory]
    [InlineData("US #1529 Skylab Event Cover 1974 Houston")]
    [InlineData("1260 Amateur Radio special event covers lot of 3")]
    public void An_event_cover_counts_as_a_first_day_cover(string title) =>
        Assert.Equal(ListingType.FirstDayCover, new ListingClassifier(new AppSettings()).Classify(title, "1529").Type);

    [Fact]
    public void A_saved_word_list_gains_event_cover_once()
    {
        var home = Path.Combine(Path.GetTempPath(), "sf-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new DataStore(home);
            var config = new AppConfig { SchemaVersion = 2 };
            config.Settings.FirstDayCoverWords = new() { "fdc" };
            store.SaveConfig(config);
            var loaded = store.LoadConfig();
            Assert.Equal(new[] { "fdc", "event cover" }, loaded.Settings.FirstDayCoverWords);
            Assert.Equal(AppConfig.CurrentSchemaVersion, loaded.SchemaVersion);
        }
        finally
        {
            Directory.Delete(home, recursive: true);
        }
    }
}

public class TopicSuggesterTests
{
    private static readonly AppSettings Settings = new();

    [Fact]
    public void Topic_names_are_read_from_the_index_lines_only()
    {
        var html = "<h4>TECHNOLOGY</h4><p><strong>Technology - Amateur Radio</strong>&nbsp; - &nbsp;<em> List Number: 5</em> - Topic Count: 9</p>" +
                   "<p><strong>Technology - Telegraphs</strong> - <em>List Number: 6</em></p><p><strong>Join today</strong> for more</p>" +
                   "<p><strong>Technology - Telegraphs</strong> - <em>List Number: 6</em></p>";
        Assert.Equal(new[] { "Technology - Amateur Radio", "Technology - Telegraphs" }, TopicSuggester.TopicNames(html, Settings));
    }

    [Theory]
    [InlineData("Technology - Amateur Radio", "Amateur Radio")]
    [InlineData("Animals - Dolphins / Porpoises", "Dolphins|Porpoises")]
    [InlineData("Space - Space Stations (Skylab, ISS, etc.)", "Space Stations|Skylab|ISS")]
    [InlineData("Lighthouses", "Lighthouses")]
    [InlineData("", "")]
    public void Search_words_come_from_the_last_part_of_the_name(string topic, string expected) =>
        Assert.Equal(expected, string.Join("|", TopicSuggester.KeywordsFor(topic, Settings)));

    [Fact]
    public void Single_stamps_are_suggested_and_sets_coins_and_foreign_items_are_not()
    {
        var html = "<a href='/1260-amateur-radio/'><img alt='1260 - 1964 5c Amateur Radio' src='a.jpg'></a>" +
                   "<img alt='4546g - 2011 Forever - Radio'><img alt='17T1 - 1947 5c Telegraph'><img alt='C86 - 1973 11c Electronics'>" +
                   "<img alt='2470-74 - 1990 25c Lighthouses'><img alt='CNS1065 - Elvis Coin'><img alt='9N376 - 1975 Berlin'>" +
                   "<img alt='1260 - 1964 5c Amateur Radio'><img alt='Mystic Stamp Company'><img alt='AC324 - 06/22/1973 USA, Skylab II Atlantic'>";
        var stamps = TopicSuggester.FromCatalogPage(html, new Uri("https://www.example.com/shop/"), Settings);
        Assert.Equal(new[] { "1260", "4546g", "17T1", "C86" }, stamps.Select(s => s.Number));
        Assert.Equal("1964 5c Amateur Radio", stamps[0].Description);
        Assert.Equal("https://www.example.com/1260-amateur-radio/", stamps[0].PageUrl);
        Assert.All(stamps, s => Assert.Equal("", s.Country));

        // The catalogue also sells other countries' stamps: those carry their country, not the home one.
        var foreign = TopicSuggester.FromCatalogPage(
            "<img alt='2706 - 1992 29c Wild Animals: Giant Panda'><img alt='731 - 2000 Marshall Islands'>" +
            "<img alt=\"1983 - 1985 China, People's Republic of\"><img alt='731 - 1933 3c Century of Progress'>" +
            "<img alt='UN1042 - 2012 45c UN New York - Giant Panda'>",
            new Uri("https://www.example.com/shop/"), Settings);
        Assert.Equal(new[] { ("", "2706"), ("Marshall Islands", "731"), ("China", "1983"), ("", "731"), ("United Nations", "1042") }, foreign.Select(s => (s.Country, s.Number)));
    }

    [Fact]
    public void Page_address_carries_the_word_and_page() =>
        Assert.Equal("https://www.mysticstamp.com/shop/?tab=products&search_query=amateur%20radio&productsPage=2",
            TopicSuggester.PageUrl(Settings, " amateur radio ", 2).AbsoluteUri);
}

public class ReportedPandaResultTests
{
    private static readonly AppSettings Settings = new();
    private static Listing Found(long id, string wantedKey, string itemKey, string title) =>
        new() { Id = id, Site = "hipstamp.com", WantedKey = wantedKey, ItemKey = itemKey, Title = title };

    [Fact]
    public void A_listing_found_for_several_stamps_is_shown_once_under_the_stamp_it_names()
    {
        var wanted = new[]
        {
            new WantedStamp { Country = "China", Number = "1983" }, new WantedStamp { Country = "China", Number = "1987" },
            new WantedStamp { Country = "China", Number = "1987a" },
        };
        var listings = new[]
        {
            Found(1, "CHINA 1987A", "item/1", "PRC China SC# 1987 Panda mini-sheet MNH"),
            Found(2, "CHINA 1987", "item/1", "PRC China SC# 1987 Panda mini-sheet MNH"),
            Found(3, "CHINA 1987", "item/2", "CHINA, PRC Scott 1983-1987 Giant Panda set"),
            Found(4, "CHINA 1983", "item/2", "CHINA, PRC Scott 1983-1987 Giant Panda set"),
            Found(5, "CHINA 1987A", "item/2", "CHINA, PRC Scott 1983-1987 Giant Panda set"),
            Found(6, "CHINA 1987A", "item/3", "China Scott 1987a souvenir sheet"),
        };

        var shown = ListingDuplicates.Distinct(listings, wanted);

        // item/1 names 1987, not 1987a; item/2 names both ends of the set, so the first on the list has it.
        Assert.Equal(new long[] { 2, 4, 6 }, shown.Select(l => l.Id));
    }

    [Theory]
    [InlineData("Maldives 1993 - Panda Bears - Souvenir Stamp Sheet - Scott #1867A", "Maldive Islands #172-186, Complete Set(15), 1966, SeaShells", false)]
    [InlineData("China PRC 1963 S59 (3-3) Giant Panda 8f Scott 709 Used", "China 1946 Sc#709- DR. SUN Surcharge", false)]
    // A few years apart is the same stamp: catalogues and sellers disagree, and overprints are dated later.
    [InlineData("Laos 1991 Sc # 336 Panda s/s", "Laos Scott 336 Souvenir Sheet (1981) Mint NH", true)]
    [InlineData("CHINA-1985-SC.1987a.-Overprinted,PANDA HOLOGRAM", "CHINA PRC Sc#1987a S/S 1996 PJZ-4 Giant Panda Ovpt. MNH", true)]
    // No year on one side, a catalogue number, a run of numbers or a catalogue's year say nothing.
    [InlineData("1985 China, People's Republic of", "China (PRC) #1987 MNH", true)]
    [InlineData("Giant Panda", "Maldive Islands 1966 SC 186", true)]
    [InlineData("1993 Maldives", "Maldives Scott 1966 and #1867 MNH", true)]
    [InlineData("1985 China, People's Republic of", "China Scott 1960-1962 set", true)]
    [InlineData("Australia Sc# 1459 Koala & Panda pair 1995", "Australia #1459 used 2026 SCV = $2.25", true)]
    public void A_listing_from_another_era_is_not_the_wanted_stamp(string notes, string title, bool expected) =>
        Assert.Equal(expected, IssueYear.Fits(title, new WantedStamp { Country = "X", Number = "1", Notes = notes }, Settings));

    [Fact]
    public void Taiwan_named_anywhere_in_a_title_decides_the_country()
    {
        var taiwan = new FoundItem("k", "https://example.com/1", "CHINA TAIWAN Sc#3851 S/S 2009 Giant Pandas Arriving At Taipei Zoo MNH", "", Format: "Asia > Stamps > Taiwan");
        Assert.Equal("Taiwan", TopicSuggester.CountryOf(taiwan, Settings));
        Assert.False(ListingCountry.Fits(taiwan, new WantedStamp { Country = "China", Number = "3851" }, Settings));
        Assert.True(ListingCountry.Fits(taiwan, new WantedStamp { Country = "Taiwan", Number = "3851" }, Settings));
        // Hong Kong in another country's title is the subject, not the country.
        var nevis = new FoundItem("k", "https://example.com/2", "Nevis 1997 - Hong Kong Pandas Bears - Souvenir Stamp Sheet - Scott #996 - MNH", "");
        Assert.True(ListingCountry.Fits(nevis, new WantedStamp { Country = "Nevis", Number = "996" }, Settings));
    }
}

public class ListingCountryTests
{
    private static readonly AppSettings Settings = new();
    private static bool Fits(string country, string title, string category = "") =>
        ListingCountry.Fits(new FoundItem("k", "https://example.com/1", title, "", Format: category), new WantedStamp { Country = country, Number = "1042" }, Settings);

    [Theory]
    // The stamps a search for United Nations 1042 really returned.
    [InlineData("United Nations", "UNITED NATIONS NY, SCOTT # 1042-1045, MNH PLATE BLOCKS - ENDANGERED SPECIES", "Worldwide > Stamps > United Nations", true)]
    [InlineData("United Nations", "Scott 1042- MNH- 8c Statue of Liberty- Liberty Series, 1958- unused mint stamp", "United States > Stamps > 1941-Now: Unused", false)]
    [InlineData("United Nations", "US SCOTT 1042 FDC BLOCK OF FOUR FLEETWOOD", "United States > Stamps > Covers", false)]
    [InlineData("United Nations", "Ghana 1987 - Musical Instruments - Souvenir Stamp Sheet - Scott #1042 - MNH", "Africa > Stamps > Ghana", false)]
    [InlineData("United Nations", "Statue Of Liberty FDC 1958 Farnam Cachet Cover Scott #1042 8c Stamp", "", false)]
    [InlineData("United Nations", "UN NY Scott 1042 Giant Panda MNH", "", true)]
    [InlineData("United Nations", "Scott 1042 Giant Panda MNH, un-hinged", "", false)]
    [InlineData("United Nations", "Scott 1042 Giant Panda MNH", "Worldwide > Stamps > United Nations", true)]
    [InlineData("China", "PRC Sc# 1042 MNH", "", true)]
    [InlineData("Marshall Islands", "Reduced-Marshall Is.-Sc#1042-unused NH set-Animals-Pandas-2000-", "", true)]
    [InlineData("Marshall Islands", "Marshall Islands 1042 MNH Giant Pandas", "United States > Stamps > Possessions", true)]
    [InlineData("China", "US Stamp Scott #C125, 1042, 44c, China Clipper, Single, MNH", "United States > Stamps > Collections, Lots", false)]
    [InlineData("Central African Republic", "Central Africa 1042 MNH", "", true)]
    // Home stamps: titles seldom say so and name places that are countries; only another country's category rules one out.
    [InlineData("US", "Scott 1042 8c Statue of Liberty", "", true)]
    [InlineData("US", "New Mexico Statehood Scott 1042", "", true)]
    [InlineData("US", "Scott 1042 Statue of Liberty", "United States > Stamps > 1941-Now: Unused", true)]
    [InlineData("US", "Ghana 1987 Scott #1042", "Africa > Stamps > Ghana", false)]
    [InlineData("US", "Scott 1042 FDC", "Stamps > Topical Stamps > Animals", true)]
    public void A_listing_must_be_a_stamp_of_the_wanted_country(string country, string title, string category, bool expected) =>
        Assert.Equal(expected, Fits(country, title, category));
}

public class EbayTopicSuggestionTests
{
    private static readonly AppSettings Settings = new();
    private static FoundItem Listing(string title, int id) => new("ebay/" + id, "https://www.ebay.com/itm/" + id, title, "");

    [Fact]
    public void Numbers_named_in_several_titles_are_suggested_most_named_first()
    {
        var listings = new[]
        {
            Listing("1964 5 cent Amateur Radio Sheet of 50, Scott #1260, Mint NH", 1),
            Listing("US Scott 1260 Amateur Radio MNH", 2),
            Listing("Amateur Radio FDC Sc. 1260 and #1260 again", 3),
            Listing("STAMP US SCOTT 1329 Voice of America FDC", 4),
            Listing("Voice of America Sc# 1329 MNH", 5),
            Listing("#3184i RADIO ENTERTAINS AMERICA FDC", 6),
            Listing("SCOTT #1953-2002 Birds & Flowers complete set", 7),
            Listing("SCOTT #1953-2002 Birds & Flowers complete set", 8),
            Listing("1964 5 cent Amateur Radio, no number given", 9),
        };
        var stamps = TopicSuggester.FromListingTitles(listings, Settings, minSellers: 2);
        Assert.Equal(new[] { "1260", "1329" }, stamps.Select(s => s.Number));
        Assert.Equal(3, stamps[0].Sellers);
        Assert.Equal("https://www.ebay.com/itm/1", stamps[0].PageUrl);
        Assert.Contains("3184i", TopicSuggester.FromListingTitles(listings, Settings, minSellers: 1).Select(s => s.Number));
    }

    [Fact]
    public void One_seller_naming_a_number_many_times_counts_once()
    {
        var listings = new[]
        {
            new FoundItem("ebay/1", "https://www.ebay.com/itm/1", "US Scott #1264 Churchill plate block", "", "allys"),
            new FoundItem("ebay/2", "https://www.ebay.com/itm/2", "US Scott #1264 Churchill corner block", "", "ALLYS"),
            new FoundItem("ebay/3", "https://www.ebay.com/itm/3", "Scott #1260 Amateur Radio", "", "allys"),
            new FoundItem("ebay/4", "https://www.ebay.com/itm/4", "Scott #1260 Amateur Radio FDC", "", "k1abc"),
        };
        var stamps = TopicSuggester.FromListingTitles(listings, Settings, minSellers: 2);
        Assert.Equal(new[] { "1260" }, stamps.Select(s => s.Number));
        Assert.Equal(2, stamps[0].Sellers);
    }

    [Theory]
    [InlineData("Amateur Radio", "Radio")]
    [InlineData("Lighthouses", null)]
    [InlineData("Space Stations|Skylab|ISS", "Space")]
    [InlineData("Ships", "Ships, Boats")]
    [InlineData("Bird", "Birds")]
    public void The_ebay_topic_is_matched_from_the_search_words(string keywords, string? expected) =>
        Assert.Equal(expected, TopicSuggester.MatchingTopic(keywords.Split('|'), new[] { "Birds", "Radio", "Ships, Boats", "Space", "Technology" }));

    [Fact]
    public async Task Topics_are_read_and_a_topic_search_sends_the_aspect_filter()
    {
        var fake = new TopicFakeEbay();
        using var client = new EbayClient(Settings, fake, fake);
        var topics = await client.TopicsAsync("EBAY_US", "261", "Topic", default);
        Assert.True(topics.Ok);
        Assert.Equal(new[] { "Flags, National Emblems", "Radio" }, topics.Topics.Select(t => t.Name));
        Assert.Equal(927, topics.Topics[1].Listings);

        var search = await client.SearchAsync("", "EBAY_US", "261", 1, "Topic", "Flags, National Emblems", default);
        Assert.True(search.Ok);
        Assert.Contains("aspect_filter=categoryId%3A261%2CTopic%3A%7BFlags%2C%20National%20Emblems%7D", fake.LastSearchUrl);
        Assert.DoesNotContain("q=", fake.LastSearchUrl);
    }

    private sealed class TopicFakeEbay : HttpMessageHandler, IEbayCredentialSource
    {
        public string LastSearchUrl { get; private set; } = "";
        public EbayCredentials? Get() => new("id", "secret");

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var url = request.RequestUri!.AbsoluteUri;
            string body;
            if (url.Contains("oauth2/token")) body = "{\"access_token\":\"t\",\"expires_in\":7200}";
            else if (url.Contains("ASPECT_REFINEMENTS"))
                body = "{\"refinement\":{\"aspectDistributions\":[{\"localizedAspectName\":\"Color\",\"aspectValueDistributions\":[{\"localizedAspectValue\":\"Red\",\"matchCount\":5}]}," +
                       "{\"localizedAspectName\":\"Topic\",\"aspectValueDistributions\":[{\"localizedAspectValue\":\"Radio\",\"matchCount\":927},{\"localizedAspectValue\":\"Flags, National Emblems\",\"matchCount\":48998}]}]}}";
            else
            {
                LastSearchUrl = url;
                body = "{\"itemSummaries\":[{\"legacyItemId\":\"1\",\"title\":\"Scott #1260\",\"itemWebUrl\":\"https://www.ebay.com/itm/1\"}]}";
            }
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(body) });
        }
    }
}

public class XlsxWriterTests
{
    [Fact]
    public void A_written_workbook_reads_back_with_its_text_numbers_and_links()
    {
        var path = Path.Combine(Path.GetTempPath(), "stampfinder-test-" + Guid.NewGuid().ToString("N") + ".xlsx");
        try
        {
            var rows = new List<IReadOnlyList<SheetCell>>
            {
                new[] { new SheetCell("7", Number: 7), new SheetCell("US 924"), new SheetCell("Telegraph <b> & \"quotes\"\u0001!", "https://shop.test/item/1?a=1&b=2"), new SheetCell("") },
                new[] { new SheetCell("8", Number: 8), new SheetCell("CHILE 631"), new SheetCell("no link", "not a web address"), new SheetCell("$2.00") },
            };
            XlsxWriter.Write(path, "ATA: Radio / Telegraph [list] that is far too long for a sheet", new[] { "ID", "Stamp", "Listing", "Price" }, rows);

            var sheet = XlsxReader.Read(path).Single();
            Assert.Equal(3, sheet.Count);
            Assert.Equal(new[] { "ID", "Stamp", "Listing", "Price" }, new[] { "A", "B", "C", "D" }.Select(c => sheet[0][c]));
            Assert.Equal(("7", "US 924", "Telegraph <b> & \"quotes\"!"), (sheet[1]["A"], sheet[1]["B"], sheet[1]["C"]));
            Assert.False(sheet[1].ContainsKey("D"));
            Assert.Equal("$2.00", sheet[2]["D"]);

            using var zip = System.IO.Compression.ZipFile.OpenRead(path);
            using var reader = new StreamReader(zip.GetEntry("xl/worksheets/_rels/sheet1.xml.rels")!.Open());
            var links = System.Xml.Linq.XDocument.Parse(reader.ReadToEnd()).Root!.Elements().Select(e => (string)e.Attribute("Target")!).ToList();
            Assert.Equal(new[] { "https://shop.test/item/1?a=1&b=2" }, links);   // only real web addresses become links
            Assert.False(File.Exists(path + ".tmp"));
        }
        finally
        {
            File.Delete(path);
        }
    }
}

public class WorldwideSuggestionTests
{
    private static readonly AppSettings Settings = new();

    private static FoundItem Listing(string title, string category, string seller = "s") =>
        new("ebay/" + title.GetHashCode(), "https://www.ebay.com/itm/1", title, "", seller, "", category);

    [Theory]
    [InlineData("Scott 726 Georgia Bicentennial MNH", "United States > Stamps > 1901-40: Unused", "US")]   // the US category wins over a state's name
    [InlineData("Chile Scott 631 Telegraph centenary MNH", "Latin America > Stamps > Chile", "Chile")]
    [InlineData("1968 Antarctica radio station Scott 851 MNH", "Latin America > Stamps > Argentina", "Argentina")]   // country only from the category
    [InlineData("Papua New Guinea Sc 512 telegraph", "Australia & Oceania > Stamps > Other", "Papua New Guinea")]
    [InlineData("Guinea-Bissau #400 Marconi", "Africa > Stamps > Other", "Guinea-Bissau")]
    [InlineData("Dominican Republic Scott 500", "Caribbean > Stamps > Other", "Dominican Republic")]
    [InlineData("Nigeria Scott 200 telegraph", "Africa > Stamps > Nigeria", "Nigeria")]
    [InlineData("Old telegraph stamp Scott 12", "Europe > Stamps > Germany & Colonies", "Germany")]
    [InlineData("US Scott 1260 Amateur Radio", "Worldwide > Stamps > Collections, Lots", "US")]
    [InlineData("Join us! telegraph stamp Scott 12", "Worldwide > Stamps > Other", null)]
    public void A_listings_country_comes_from_its_category_and_title(string title, string category, string? expected) =>
        Assert.Equal(expected, TopicSuggester.CountryOf(Listing(title, category), Settings));

    [Fact]
    public void Telegraph_numbers_are_read_from_home_titles_but_not_from_a_run()
    {
        const string us = "United States > Stamps > Back of Book > Telegraph";
        var listings = new[]
        {
            Listing("Scott 16T99 - Telegraph Stamp Single. MNH. OG. 16T99", us, "a"),
            Listing("US Scott #16T99 Western Union 1c Green Morse Telegraph Stamps - Pane of 5", us, "b"),
            Listing("Revenue telegraph #16t101 Western Union Collection", us, "c"),
            Listing("Scott 16T99 - 16T103 - Telegraph Stamp Set Of 5. MNH. OG. 16T99s5c", us, "d"),
            Listing("16T100-16T102 Western Union Intact Booklet of 8 Panes of Stamps", us, "e"),
            Listing("US Telegraph 15T49, 15T50 & 15T51 used", us, "f"),
            Listing("Chile telegraph 16T55 Scott 631", "Latin America > Stamps > Chile", "g"),
        };

        var stamps = TopicSuggester.FromListingTitles(listings, Settings, minSellers: 1, worldwide: true);

        Assert.Equal(new[] { ("US", "16T99", 2), ("Chile", "631", 1), ("US", "16T101", 1) }, stamps.Select(s => (s.Country, s.Number, s.Sellers)));
    }

    [Fact]
    public void Worldwide_suggestions_carry_the_country_and_skip_other_catalogues_and_unknown_countries()
    {
        var listings = new[]
        {
            Listing("Chile Scott 631 Telegraph centenary MNH", "Latin America > Stamps > Chile", "a"),
            Listing("CHILE Sc 631 telegraph used", "Latin America > Stamps > Chile", "b"),
            Listing("US 1944 Telegraph Centenary Scott #924 MNH", "United States > Stamps > 1941-Now: Unused", "a"),
            Listing("BOLIVIA Mi# 1059B telegraph imperf", "Latin America > Stamps > Bolivia", "c"),
            Listing("Telegraph stamp Scott 77 nice", "Worldwide > Stamps > Other", "d"),
        };

        var stamps = TopicSuggester.FromListingTitles(listings, Settings, minSellers: 1, worldwide: true);

        Assert.Equal(new[] { ("Chile", "631", 2), ("US", "924", 1) }, stamps.Select(s => (s.Country, s.Number, s.Sellers)));

        // Abroad only "Scott"/"Sc" marks a Scott number: sheet numbers, other catalogues and catalogue values do not.
        var noise = new[]
        {
            Listing("PANDAS Giant Panda Bears MNH 1v-Stamp Sheet #6 (2020 Togo)", "Africa > Stamps > Togo", "a"),
            Listing("China PRC #Mi2631 MNH 1995 Giant Panda [2598]", "Asia > Stamps > China", "b"),
            Listing("China PRC 1973 Stamp Set +Panda +MNH OG +SCV14=230$", "Asia > Stamps > China", "c"),
            Listing("TONGA, SC 1225, 2013 Giant Panda souvenir sheet", "Australia & Oceania > Stamps > Tonga", "d"),
            Listing("#B7 Healing PTSD FDC on Panda Cachet", "United States > Stamps > Covers", "e"),
            Listing("#5557 Chien-Shiung Wu, addressed, on Panda cachet", "United States > Stamps > Covers", "f"),
            Listing("Germany Scott 2611 on cover, World Wildlife Fund panda", "Europe > Stamps > Germany", "g"),
            Listing("US Scott #2706 Giant Panda 29c MNH", "United States > Stamps > 1941-Now: Unused", "h"),
        };
        // Covers are no source: there the topic word describes the envelope, not the stamp.
        Assert.Equal(new[] { ("Tonga", "1225"), ("US", "2706") },
            TopicSuggester.FromListingTitles(noise, Settings, minSellers: 1, worldwide: true).Select(s => (s.Country, s.Number)));
        // Without worldwide every listing is taken as a stamp of the suggestion country, as for the US topic category.
        Assert.All(TopicSuggester.FromListingTitles(listings, Settings, minSellers: 1), s => Assert.Equal("US", s.Country));
    }

    [Fact]
    public void A_list_the_user_made_is_editable_and_a_checklist_is_not()
    {
        var config = Make.Config("65");
        config.Checklists.Add(new WantedList { Name = "Checklist", Stamps = { new WantedStamp { Country = "Chile", Number = "631" } } });
        config.Checklists.Add(new WantedList { Name = "Telegraph", Editable = true, Stamps = { new WantedStamp { Country = "US", Number = "924" } } });
        Assert.Empty(ConfigValidator.Validate(config));

        Assert.True(config.ActiveIsEditable);
        config.ActiveList = "Checklist";
        Assert.False(config.ActiveIsEditable);
        config.ActiveList = "telegraph";
        Assert.True(config.ActiveIsEditable);
        Assert.Equal("US 924", config.ActiveWanted.Single().Key);
    }
}

public class ListingPictureTests
{
    private static readonly System.Text.RegularExpressions.Regex ItemPattern = new(Make.Site().ItemLinkPattern);

    [Fact]
    public void A_listing_photo_is_read_from_the_page_data_or_from_the_listing_block()
    {
        var html = "<html><body>"
            + "<div class='card'><a href='/item/1?ref=a'>Chile Scott 631 MNH</a><span>$2.00</span></div>"
            + "<div class='card'><img src='data:image/gif;base64,AAAA' data-src='/photos/2.jpg'><a href='/item/2?ref=a'>Chile Scott 631 used</a><span>$1.00</span></div>"
            + "<div class='card'><a href='/item/3?ref=a'>Chile Scott 631 block</a><span>$9.00</span></div>"
            + "<script type=\"application/json\" id=\"" + ListingExtractor.PageDataElementId + "\">"
            + "[{\"url\":\"https://shop.test/item/1\",\"image\":\"https://img.shop.test/1.jpg\"}]</script></body></html>";
        var items = ListingExtractor.Extract(html, new Uri("https://shop.test/search?q=x"), ItemPattern);

        Assert.Equal("https://img.shop.test/1.jpg", items.Single(i => i.Url.Contains("/item/1?")).ImageUrl);
        Assert.Equal("https://shop.test/photos/2.jpg", items.Single(i => i.Url.Contains("/item/2?")).ImageUrl);
        Assert.Equal("", items.Single(i => i.Url.Contains("/item/3?")).ImageUrl);
    }

    [Fact]
    public async Task Ebay_listings_carry_the_full_size_photo_or_else_the_small_one()
    {
        var fake = new FakeEbay();
        fake.SearchAnswers.Enqueue((System.Net.HttpStatusCode.OK,
            "{\"itemSummaries\":[" +
            "{\"legacyItemId\":\"1\",\"title\":\"A\",\"itemWebUrl\":\"https://www.ebay.com/itm/1\",\"image\":{\"imageUrl\":\"https://i.test/small1.jpg\"},\"thumbnailImages\":[{\"imageUrl\":\"https://i.test/large1.jpg\"}]}," +
            "{\"legacyItemId\":\"2\",\"title\":\"B\",\"itemWebUrl\":\"https://www.ebay.com/itm/2\",\"image\":{\"imageUrl\":\"https://i.test/small2.jpg\"}}," +
            "{\"legacyItemId\":\"3\",\"title\":\"C\",\"itemWebUrl\":\"https://www.ebay.com/itm/3\"}]}"));
        using var client = new EbayClient(new AppSettings(), fake, fake);
        var items = (await client.SearchAsync("x", "EBAY_US", "", 1, default)).Items;

        Assert.Equal(new[] { "https://i.test/large1.jpg", "https://i.test/small2.jpg", "" }, items.Select(i => i.ImageUrl));
    }

    [Fact]
    public void Photo_candidates_name_the_number_have_a_photo_and_put_single_stamps_of_the_country_first()
    {
        var stamp = new WantedStamp { Country = "Chile", Number = "631" };
        var items = new[]
        {
            new FoundItem("a", "https://shop.test/a", "Chile 631 collection lot of 40 stamps", "", ImageUrl: "https://i.test/a.jpg"),
            new FoundItem("b", "https://shop.test/b", "Scott 631 MNH", "", ImageUrl: "https://i.test/b.jpg"),
            new FoundItem("c", "https://shop.test/c", "Chile Scott 631 MNH", "", ImageUrl: "https://i.test/c.jpg"),
            new FoundItem("d", "https://shop.test/d", "Chile Scott 631 used", ""),                                        // no photo
            new FoundItem("e", "https://shop.test/e", "Chile Scott 6310 MNH", "", ImageUrl: "https://i.test/e.jpg"),      // another number
            new FoundItem("f", "https://shop.test/f", "Chile Scott 631 baseball card", "", ImageUrl: "https://i.test/f.jpg"),
        };

        var found = ListingPictureFinder.Candidates(items, stamp, new ListingClassifier(new AppSettings()));

        Assert.Equal(new[] { "https://i.test/c.jpg", "https://i.test/a.jpg", "https://i.test/b.jpg" }, found.Select(p => p.ImageUrl));
        Assert.Equal("https://shop.test/c", found[0].PageUrl);
    }
}

public class ChecklistTests
{
    private static readonly AppSettings Settings = new();

    /// <summary>A small workbook in the checklists' layout: a cover sheet, then the list with title lines above the headings.</summary>
    private static string WriteWorkbook(string folder, string listRows)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "list.xlsx");
        using var zip = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create);
        void Part(string name, string xml)
        {
            using var writer = new StreamWriter(zip.CreateEntry(name).Open());
            writer.Write(xml);
        }
        const string ns = "xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"";
        Part("xl/sharedStrings.xml", $"<sst {ns}><si><t>Test Checklist 7: Technology - Widgets</t></si><si><t>Country</t></si><si><t>Scott</t></si>" +
            "<si><t>Description</t></si><si><t>Year</t></si><si><t>Denom</t></si><si><r><t>United </t></r><r><t>States</t></r></si><si><t>Bolivia</t></si></sst>");
        Part("xl/worksheets/sheet1.xml", $"<worksheet {ns}><sheetData><row r=\"1\"><c r=\"A1\" t=\"inlineStr\"><is><t>Policy text</t></is></c></row></sheetData></worksheet>");
        Part("xl/worksheets/sheet2.xml", $"<worksheet {ns}><sheetData>" +
            "<row r=\"1\"><c r=\"A1\" t=\"s\"><v>0</v></c></row>" +
            "<row r=\"2\"><c r=\"A2\" t=\"inlineStr\"><is><t>Stamp ID</t></is></c><c r=\"C2\" t=\"s\"><v>1</v></c><c r=\"D2\" t=\"s\"><v>4</v></c><c r=\"G2\" t=\"s\"><v>5</v></c><c r=\"H2\" t=\"s\"><v>2</v></c><c r=\"I2\" t=\"s\"><v>3</v></c></row>" +
            listRows + "</sheetData></worksheet>");
        return path;
    }

    private static string Row(int r, string countryIndex, string year, string denom, string scott, string description) =>
        $"<row r=\"{r}\"><c r=\"A{r}\"><v>{r}</v></c><c r=\"C{r}\" t=\"s\"><v>{countryIndex}</v></c><c r=\"D{r}\"><v>{year}</v></c>" +
        $"<c r=\"G{r}\" t=\"inlineStr\"><is><t>{denom}</t></is></c><c r=\"H{r}\" t=\"str\"><v>{scott}</v></c><c r=\"I{r}\" t=\"inlineStr\"><is><t>{description}</t></is></c></row>";

    [Fact]
    public void A_checklist_workbook_becomes_an_unticked_wanted_list()
    {
        var folder = Path.Combine(Path.GetTempPath(), "sf-" + Guid.NewGuid().ToString("N"));
        try
        {
            var path = WriteWorkbook(folder,
                Row(3, "6", "1964", "5c", "1260", "Amateur Radio") +
                Row(4, "7", "1979", "3 b", "638", "Radio Club") +
                Row(5, "7", "0", "Various", "938-41", "A set") +
                Row(6, "7", "1980", "1 b", "", "No number") +
                Row(7, "7", "1981", "2 b", "638", "The same number again"));
            var import = ChecklistImporter.Read(path, Settings);

            Assert.Equal("Test Checklist 7: Technology - Widgets", import.Name);
            Assert.Equal(new[] { "US 1260", "BOLIVIA 638", "BOLIVIA 938-41" }, import.Stamps.Select(s => s.Key));
            Assert.Equal("1964 5c: Amateur Radio", import.Stamps[0].Notes);
            Assert.Equal("Various: A set", import.Stamps[2].Notes);
            Assert.All(import.Stamps, s => Assert.False(s.Include));
            Assert.Equal(1, import.WithoutNumber);
            Assert.Equal(1, import.Repeats);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void A_file_that_is_not_a_checklist_is_refused_with_a_reason()
    {
        var folder = Path.Combine(Path.GetTempPath(), "sf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var notZip = Path.Combine(folder, "a.xlsx");
            File.WriteAllText(notZip, "not a workbook");
            Assert.ThrowsAny<InvalidDataException>(() => ChecklistImporter.Read(notZip, Settings));

            var other = Path.Combine(folder, "b.xlsx");
            using (var zip = System.IO.Compression.ZipFile.Open(other, System.IO.Compression.ZipArchiveMode.Create))
            using (var writer = new StreamWriter(zip.CreateEntry("xl/worksheets/sheet1.xml").Open()))
                writer.Write("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData><row><c t=\"inlineStr\"><is><t>Shopping</t></is></c></row></sheetData></worksheet>");
            Assert.Contains("does not look like a checklist", Assert.Throws<InvalidDataException>(() => ChecklistImporter.Read(other, Settings)).Message);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Only_the_list_in_use_is_searched_and_keeps_results()
    {
        var config = new AppConfig { Sites = { new SiteConfig { Name = "site" } } };
        config.Wanted.Add(new WantedStamp { Country = "US", Number = "65" });
        config.Checklists.Add(new WantedList { Name = "Radio", Stamps = { new WantedStamp { Country = "Bolivia", Number = "638" } } });
        Assert.Same(config.Wanted, config.ActiveWanted);

        config.ActiveList = "radio";
        Assert.Equal(new[] { "BOLIVIA 638" }, config.ActiveWanted.Select(s => s.Key));
        Assert.Empty(ConfigValidator.Validate(config));

        var previous = new ResultsFile();
        previous.Listings.Add(new Listing { Site = "site", WantedKey = "US 65", ItemKey = "a", Url = "https://example.com/a" });
        var outcome = new PairOutcome { Site = "site", WantedKey = "BOLIVIA 638", Success = true, Items = new[] { new FoundItem("b", "https://example.com/b", "Bolivia 638", "") } };
        var merged = ResultMerger.Merge(previous, new[] { outcome }, config, DateTime.UtcNow).Results;
        Assert.Equal(new[] { "BOLIVIA 638" }, merged.Listings.Select(l => l.WantedKey));

        config.ActiveList = "gone";
        Assert.Contains(ConfigValidator.Validate(config), e => e.Contains("does not exist"));
    }

    [Fact]
    public void Lists_survive_a_save_and_load()
    {
        var home = Path.Combine(Path.GetTempPath(), "sf-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new DataStore(home);
            var config = new AppConfig { ActiveList = "Radio" };
            config.Checklists.Add(new WantedList { Name = "Radio", Source = "r.xlsx", Stamps = { new WantedStamp { Country = "Bolivia", Number = "638", Include = false } } });
            store.SaveConfig(config);
            var loaded = store.LoadConfig();
            Assert.Equal("Radio", loaded.ActiveList);
            Assert.Equal("BOLIVIA 638", loaded.ActiveWanted.Single().Key);
            Assert.DoesNotContain("ActiveWanted", File.ReadAllText(store.ConfigPath));
        }
        finally
        {
            Directory.Delete(home, recursive: true);
        }
    }
}

/// <summary>A website that answers each search with one listing, or with what a test tells it to.</summary>
internal sealed class ScriptedFetcher : IPageFetcher
{
    private readonly Func<Uri, int, Task<FetchResult>> _answer;
    private int _calls;

    public ScriptedFetcher(Func<Uri, int, Task<FetchResult>> answer) => _answer = answer;

    public int Calls => Volatile.Read(ref _calls);

    public Task<FetchResult> GetAsync(Uri uri, CancellationToken ct) => _answer(uri, Interlocked.Increment(ref _calls));

    public static FetchResult Listing(Uri uri, int id) =>
        new() { FinalUri = uri, Status = 200, Html = Make.ResultsPage((id, "US Scott 1 2 3 4 5 6 stamp")) };

    public static FetchResult Status(Uri uri, int status) => new() { FinalUri = uri, Status = status };
}

public class FasterSearchTests
{
    private static readonly WantedStamp[] Six = Enumerable.Range(1, 6).Select(n => Make.Stamp(n.ToString())).ToArray();

    private static AppSettings Settings(int pauses = 3) => new()
    {
        DelayBetweenRequestsMs = 0, RateLimitPauseSeconds = 0, RateLimitMaxPauses = pauses,
    };

    private static SiteConfig Loose(string name = "Shop")
    {
        var site = Make.Site(name);
        site.RequireNumberInTitle = false;
        return site;
    }

    [Fact]
    public async Task Websites_are_searched_side_by_side()
    {
        // Each website's first request waits until the other website's has arrived:
        // searched one after the other, neither would ever finish.
        var arrived = new[] { new TaskCompletionSource(), new TaskCompletionSource() };
        var a = new ScriptedFetcher(async (uri, n) => { arrived[0].TrySetResult(); await arrived[1].Task; return ScriptedFetcher.Listing(uri, n); });
        var b = new ScriptedFetcher(async (uri, n) => { arrived[1].TrySetResult(); await arrived[0].Task; return ScriptedFetcher.Listing(uri, n); });
        var first = Loose("First");
        var second = Loose("Second");
        second.Access = AccessMode.Browser;

        var run = new SearchRunner(new SiteAccess(a, b), Settings()).RunAsync(new[] { first, second }, Six, null, default);
        var outcomes = await run.WaitAsync(TimeSpan.FromSeconds(20));

        Assert.Equal(12, outcomes.Count);
        Assert.All(outcomes, o => Assert.True(o.Success, o.Error));
        // Reported in website order, then list order, however the answers arrived.
        Assert.Equal(Enumerable.Repeat("First", 6).Concat(Enumerable.Repeat("Second", 6)), outcomes.Select(o => o.Site));
        Assert.Equal(Six.Select(s => s.Key), outcomes.Take(6).Select(o => o.WantedKey));
    }

    [Fact]
    public async Task A_search_service_takes_several_searches_at_once_but_no_more_than_the_setting()
    {
        var settings = Settings();
        settings.ApiParallelRequests = 3;
        var handler = new CountingEbay();
        using var client = new EbayClient(settings, handler, handler);
        var site = new SiteConfig { Name = "ebay.com", Access = AccessMode.EbayApi, EbayMarketplaceId = "EBAY_US", QueryFormat = "{country} Scott {number}", Enabled = true };
        var wanted = Enumerable.Range(1, 12).Select(n => Make.Stamp(n.ToString())).ToArray();

        var outcomes = await new SearchRunner(new SiteAccess(new FakeFetcher(), null, client), settings).RunAsync(new[] { site }, wanted, null, default);

        Assert.Equal(12, outcomes.Count);
        Assert.All(outcomes, o => Assert.True(o.Success, o.Error));
        Assert.Equal(3, handler.MostAtOnce);
        Assert.Equal(1, handler.TokenRequests);   // one token however many searches wanted it at the same moment
    }

    private sealed class CountingEbay : HttpMessageHandler, IEbayCredentialSource
    {
        private int _now, _most, _tokens;
        public int MostAtOnce => _most;
        public int TokenRequests => _tokens;
        public EbayCredentials? Get() => new("id", "secret");

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.Method == HttpMethod.Post)
            {
                Interlocked.Increment(ref _tokens);
                await Task.Delay(30, ct);
                return new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent("{\"access_token\":\"t\",\"expires_in\":7200}") };
            }
            var now = Interlocked.Increment(ref _now);
            int seen;
            while (now > (seen = Volatile.Read(ref _most))) Interlocked.CompareExchange(ref _most, now, seen);
            await Task.Delay(40, ct);
            Interlocked.Decrement(ref _now);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(FakeEbay.Page(false)) };
        }
    }

    [Fact]
    public async Task Recently_searched_pairs_are_not_asked_again_and_each_finished_search_is_handed_on()
    {
        var fetcher = new ScriptedFetcher((uri, n) => Task.FromResult(ScriptedFetcher.Listing(uri, n)));
        var handed = new List<PairOutcome>();
        var options = new SearchRunOptions
        {
            IsFresh = (site, key) => key is "US 1" or "US 2",
            OnOutcome = o => { lock (handed) handed.Add(o); },
        };

        var outcomes = await new SearchRunner(fetcher, Settings()).RunAsync(new[] { Loose() }, Six, null, default, options);

        Assert.Equal(new[] { "US 3", "US 4", "US 5", "US 6" }, outcomes.Select(o => o.WantedKey));
        Assert.Equal(4, fetcher.Calls);
        Assert.Equal(4, handed.Count);
        Assert.All(outcomes, o => Assert.NotNull(o.SearchedUtc));
    }

    [Fact]
    public async Task Too_many_requests_is_waited_out_and_the_same_stamp_asked_again()
    {
        // The third and fourth requests are refused; the site then answers again.
        var fetcher = new ScriptedFetcher((uri, n) => Task.FromResult(n is 3 or 4 ? ScriptedFetcher.Status(uri, 429) : ScriptedFetcher.Listing(uri, n)));
        var messages = new List<string>();

        var outcomes = await new SearchRunner(fetcher, Settings())
            .RunAsync(new[] { Loose() }, Six, new Inline(p => messages.Add(p.Message)), default);

        Assert.All(outcomes, o => Assert.True(o.Success, o.Error));
        Assert.Equal(8, fetcher.Calls);
        Assert.Equal(2, messages.Count(m => m.Contains("too many requests")));
    }

    [Fact]
    public async Task A_site_that_keeps_refusing_is_left_alone_and_says_why()
    {
        var fetcher = new ScriptedFetcher((uri, n) => Task.FromResult(n <= 2 ? ScriptedFetcher.Listing(uri, n) : ScriptedFetcher.Status(uri, 429)));

        var outcomes = await new SearchRunner(fetcher, Settings(pauses: 2)).RunAsync(new[] { Loose() }, Six, null, default);

        Assert.Equal(new[] { true, true, false, false, false, false }, outcomes.Select(o => o.Success));
        Assert.Equal(5, fetcher.Calls);   // two answered, one refused, asked again after each of the two waits
        Assert.True(outcomes[2].RateLimited);
        Assert.All(outcomes.Skip(3), o => Assert.Contains("too many requests", o.Error));
    }

    [Fact]
    public async Task Scattered_failures_do_not_stop_a_site_only_failures_in_a_row_do()
    {
        var odd = new ScriptedFetcher((uri, n) => Task.FromResult(n % 2 == 1 ? ScriptedFetcher.Status(uri, 500) : ScriptedFetcher.Listing(uri, n)));
        var outcomes = await new SearchRunner(odd, Settings()).RunAsync(new[] { Loose() }, Six, null, default);
        Assert.Equal(6, odd.Calls);
        Assert.Equal(3, outcomes.Count(o => o.Success));

        var dead = new ScriptedFetcher((uri, n) => Task.FromResult(ScriptedFetcher.Status(uri, 500)));
        outcomes = await new SearchRunner(dead, Settings()).RunAsync(new[] { Loose() }, Six, null, default);
        Assert.Equal(Settings().MaxFailuresPerSite, dead.Calls);
        Assert.All(outcomes, o => Assert.False(o.Success));
    }

    [Fact]
    public async Task A_cancelled_run_has_already_handed_on_what_it_finished()
    {
        using var cancel = new CancellationTokenSource();
        var fetcher = new ScriptedFetcher((uri, n) =>
        {
            if (n == 4) cancel.Cancel();
            return Task.FromResult(ScriptedFetcher.Listing(uri, n));
        });
        var handed = new List<PairOutcome>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new SearchRunner(fetcher, Settings())
            .RunAsync(new[] { Loose() }, Six, null, cancel.Token, new SearchRunOptions { OnOutcome = handed.Add }));

        Assert.Equal(new[] { "US 1", "US 2", "US 3", "US 4" }, handed.Select(o => o.WantedKey));
    }

    private sealed class Inline : IProgress<SearchProgress>
    {
        private readonly Action<SearchProgress> _report;
        public Inline(Action<SearchProgress> report) => _report = report;
        public void Report(SearchProgress value) { lock (this) _report(value); }
    }

    [Fact]
    public void A_stopped_search_keeps_what_it_found_and_leaves_the_rest_exactly_as_it_was()
    {
        var config = Make.Config("65", "73", "99");
        var first = ResultMerger.Merge(new ResultsFile(),
            new[] { Make.Ok("US 65", "1"), Make.Ok("US 73", "7"), Make.Ok("US 99", "9") }, config, Make.T1).Results;

        // The second search reached 65 only (new listing 2), failed on 73, and never got to 99.
        var second = ResultMerger.Merge(first, new[] { Make.Ok("US 65", "1", "2"), Make.Fail("US 73") }, config, Make.T2).Results;

        Assert.Equal(new[] { "1", "2", "7", "9" }, second.Listings.Select(l => l.ItemKey).OrderBy(k => k));
        bool IsNew(string item) => second.Listings.Single(l => l.ItemKey == item).IsNew;
        Assert.False(IsNew("1"));
        Assert.True(IsNew("2"));
        Assert.False(IsNew("7"));   // asked again and failed: kept, no longer new
        Assert.True(IsNew("9"));    // not asked: untouched

        Assert.Equal(Make.T2, second.Searched[ResultMerger.PairKey("Shop", "US 65")]);
        Assert.Equal(Make.T1, second.Searched[ResultMerger.PairKey("Shop", "US 73")]);   // a failure is not a search done
        Assert.Equal(Make.T1, second.Searched[ResultMerger.PairKey("Shop", "US 99")]);
    }

    [Fact]
    public void Fresh_means_searched_successfully_within_the_hours_given()
    {
        var results = ResultMerger.Merge(new ResultsFile(), new[] { Make.Ok("US 65", "1"), Make.Fail("US 73") }, Make.Config("65", "73"), Make.T1).Results;
        var twelveHours = TimeSpan.FromHours(12);

        Assert.True(ResultMerger.IsFresh(results, "Shop", "US 65", Make.T1.AddHours(11), twelveHours));
        Assert.True(ResultMerger.IsFresh(results, "shop", "US 65", Make.T1.AddHours(11), twelveHours));
        Assert.False(ResultMerger.IsFresh(results, "Shop", "US 65", Make.T1.AddHours(12), twelveHours));
        Assert.False(ResultMerger.IsFresh(results, "Shop", "US 73", Make.T1.AddHours(1), twelveHours));    // it failed
        Assert.False(ResultMerger.IsFresh(results, "Shop", "US 99", Make.T1.AddHours(1), twelveHours));    // never searched
        Assert.False(ResultMerger.IsFresh(results, "Shop", "US 65", Make.T1.AddHours(1), TimeSpan.Zero));  // skipping switched off
    }

    [Fact]
    public void An_unticked_or_removed_stamp_is_no_longer_counted_as_searched()
    {
        var both = Make.Config("65", "73");
        var results = ResultMerger.Merge(new ResultsFile(), new[] { Make.Ok("US 65", "1"), Make.Ok("US 73", "7") }, both, Make.T1).Results;

        both.Wanted[1].Include = false;
        var merged = ResultMerger.Merge(results, Array.Empty<PairOutcome>(), both, Make.T2).Results;
        Assert.Equal(ResultMerger.PairKey("Shop", "US 65"), Assert.Single(merged.Searched).Key);

        ResultMerger.Prune(results, Make.Config("73"));
        Assert.Equal(ResultMerger.PairKey("Shop", "US 73"), Assert.Single(results.Searched).Key);
    }

    [Fact]
    public void The_time_of_each_search_survives_saving_and_results_saved_before_it_existed_still_load()
    {
        var home = Path.Combine(Path.GetTempPath(), "sf-fast-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new DataStore(home);
            var outcome = new PairOutcome { Site = "Shop", WantedKey = "US 65", Success = true, SearchedUtc = Make.T1.AddMinutes(5),
                Items = new[] { new FoundItem("1", "https://shop.test/item/1", "Stamp 1", "$1.00") } };
            store.SaveResults(ResultMerger.Merge(new ResultsFile(), new[] { outcome }, Make.Config("65"), Make.T2).Results);

            var loaded = store.LoadResults();
            Assert.Equal(Make.T1.AddMinutes(5), loaded.Searched[ResultMerger.PairKey("shop", "US 65")]);
            Assert.Equal(Make.T1.AddMinutes(5), Assert.Single(loaded.Listings).FirstSeenUtc);

            File.WriteAllText(store.ResultsPath, "{\"SchemaVersion\":2,\"Listings\":[],\"Searched\":null}");
            Assert.Empty(store.LoadResults().Searched);
            File.WriteAllText(store.ResultsPath, "{\"SchemaVersion\":2,\"Listings\":[]}");
            Assert.Empty(store.LoadResults().Searched);
        }
        finally
        {
            Directory.Delete(home, recursive: true);
        }
    }

    [Theory]
    [InlineData(0, 0, 12, 60, 300, 3, false)]
    [InlineData(4, 0, 12, 60, 300, 3, true)]
    [InlineData(4, -1, 12, 60, 300, 3, false)]
    [InlineData(4, 0, -1, 60, 300, 3, false)]
    [InlineData(4, 0, 0, 60, 300, 0, true)]
    [InlineData(4, 0, 12, 1, 300, 3, false)]
    [InlineData(4, 0, 12, 60, 0, 3, false)]
    [InlineData(4, 0, 12, 60, 300, -1, false)]
    public void Search_pacing_settings_are_checked(int parallel, int apiDelay, int freshHours, int saveEvery, int pause, int pauses, bool valid)
    {
        var config = Make.Config("65");
        config.Settings.ApiParallelRequests = parallel;
        config.Settings.ApiDelayBetweenRequestsMs = apiDelay;
        config.Settings.SearchFreshHours = freshHours;
        config.Settings.SearchSaveEverySeconds = saveEvery;
        config.Settings.RateLimitPauseSeconds = pause;
        config.Settings.RateLimitMaxPauses = pauses;
        Assert.Equal(valid, ConfigValidator.Validate(config).Count == 0);
    }
}

public class CatalogTopicTests
{
    private const string Telegraph = "US Stamps>Stamp Types>Telegraph";

    private static AppSettings Settings() => new() { CatalogTopicDelayMs = 0, CatalogTopicPageSize = 2, CatalogTopicMaxPages = 5 };

    private static string Item(string sku, string name, string image = "https://cdn.example/pic.jpg", string url = "/item/") =>
        $"{{\"sku\":\"{sku}\",\"name\":\"{name}\",\"imageUrl\":\"{image}\",\"url\":\"{url}\"}}";

    private static string Page(int totalPages, int total, string facetValues, params string[] items) =>
        $"{{\"pagination\":{{\"totalResults\":{total},\"totalPages\":{totalPages}}},\"results\":[{string.Join(",", items)}]," +
        $"\"facets\":[{{\"field\":\"custom_country\",\"values\":[{{\"value\":\"{Telegraph}>Nope\",\"count\":9}}]}},{{\"field\":\"categories_hierarchy\",\"values\":[{facetValues}]}}]}}";

    private static FetchResult Json(Uri uri, string json) => new() { FinalUri = uri, Status = 200, Html = json };

    [Fact]
    public void Page_address_carries_the_escaped_topic_the_page_and_the_size()
    {
        var uri = CatalogTopics.PageUrl(new AppSettings(), Telegraph, 3, 96);
        Assert.Contains("filter.categories_hierarchy=US%20Stamps%3EStamp%20Types%3ETelegraph", uri.AbsoluteUri);
        Assert.Contains("page=3", uri.Query);
        Assert.Contains("resultsPerPage=96", uri.Query);
    }

    [Fact]
    public void A_home_stamp_takes_the_default_country_its_description_and_its_picture_and_is_not_ticked()
    {
        var page = CatalogTopics.ParsePage(Page(1, 1, "",
            Item("United States 1T3", "1T3 - 1881 5c American Rapid, &quot;Prepaid&quot;", url: "/1t3-1881/")), Telegraph, Settings());

        var stamp = Assert.Single(page.Stamps);
        Assert.Equal("US", stamp.Country);
        Assert.Equal("1T3", stamp.Number);
        Assert.Equal("1881 5c American Rapid, \"Prepaid\"", stamp.Notes);
        Assert.False(stamp.Include);
        Assert.Equal("https://cdn.example/pic.jpg", stamp.PictureImageUrl);
        Assert.Equal("https://www.mysticstamp.com/1t3-1881/", stamp.PicturePageUrl);
        Assert.Equal(0, page.Skipped);
    }

    [Fact]
    public void A_foreign_stamp_keeps_its_country_and_gets_no_remembered_picture()
    {
        var page = CatalogTopics.ParsePage(Page(1, 1, "", Item("Malaya Negri Sembilan 4", "4 - 1894 Malaya Negri Sembilan")), "Worldwide", Settings());

        var stamp = Assert.Single(page.Stamps);
        Assert.Equal("Malaya Negri Sembilan", stamp.Country);
        Assert.Equal("4", stamp.Number);
        Assert.Equal("", stamp.PictureImageUrl);
    }

    [Fact]
    public void A_placeholder_picture_is_not_remembered()
    {
        var page = CatalogTopics.ParsePage(Page(1, 1, "", Item("United States 16T1", "16T1 - 1871 Western Union", image: "https://cdn.example/coming-soon.jpg")), Telegraph, Settings());
        Assert.Equal("", Assert.Single(page.Stamps).PictureImageUrl);
    }

    [Theory]
    [InlineData("Bhutan 54-55", "54-55 - 1966 Bhutan", "54,55")]
    [InlineData("Micronesia C19-20", "C19-20 - 1986 Micronesia", "C19,C20")]
    [InlineData("United States 2470-74", "2470-74 - 1990 25c Lighthouses", "2470,2471,2472,2473,2474")]
    [InlineData("United States 15TO7", "15TO7 - 1900 Postal Telegraph", "15TO7")]
    [InlineData("Bhutan 127Cd", "127Cd - 1971 Bhutan", "127Cd")]
    public void Plain_sets_become_their_stamps_and_odd_single_numbers_are_kept(string sku, string name, string expected)
    {
        var page = CatalogTopics.ParsePage(Page(1, 1, "", Item(sku, name)), "Worldwide", Settings());
        Assert.Equal(expected, string.Join(",", page.Stamps.Select(s => s.Number)));
        Assert.Equal(0, page.Skipped);
        if (page.Stamps.Count > 1) Assert.All(page.Stamps, s => Assert.EndsWith("(set " + name[..name.IndexOf(" - ")] + ")", s.Notes));
    }

    [Theory]
    [InlineData("Australia 431//1258", "431//1258 - 1968-92 Australia")]          // some stamps of a run
    [InlineData("Burkina Faso 298/C168", "298/C168 - 1973 Burkina Faso")]
    [InlineData("Dubai 118a-b", "118a-b - 1969 Dubai")]
    [InlineData("Maldive Islands MDS161", "MDS161 - 1988 Disney's Space Exploration")]   // the catalogue's own stock number
    [InlineData("Worldwide Stamps M12345", "M12345 - 100 Space Stamps")]                 // a packet
    [InlineData("United States 100-300", "100-300 - too many to be a set")]
    [InlineData("United States 55-54", "55-54 - backwards")]
    [InlineData("Mounts 99", "Clear mounts, pack of 22")]                                  // no number caption
    [InlineData("Something else", "65 - a number the stock code does not end with")]
    public void Items_that_are_not_single_stamps_or_plain_sets_are_counted_and_left_out(string sku, string name)
    {
        var page = CatalogTopics.ParsePage(Page(1, 1, "", Item(sku, name)), "Worldwide", Settings());
        Assert.Empty(page.Stamps);
        Assert.Equal(1, page.Skipped);
        Assert.Equal(1, page.Items);
    }

    [Fact]
    public void Children_are_the_categories_directly_below_sorted_by_name()
    {
        var values = "{\"value\":\"US Stamps&gt;Stamp Types&gt;Telegraph\",\"count\":200}," +
                     "{\"value\":\"US Stamps&gt;Stamp Types&gt;Airmails (C)\",\"count\":236}," +
                     "{\"value\":\"US Stamps&gt;Stamp Types&gt;Telegraph&gt;Deeper\",\"count\":5}," +
                     "{\"value\":\"US Stamps&gt;Stamp Types\",\"count\":900}," +
                     "{\"value\":\"Worldwide&gt;Asia\",\"count\":7}";
        var page = CatalogTopics.ParsePage(Page(1, 0, values), "US Stamps>Stamp Types", Settings());

        Assert.Equal(new[] { "Airmails (C)", "Telegraph" }, page.Children.Select(c => c.Name));
        Assert.Equal(Telegraph, page.Children[1].Path);
        Assert.Equal(200, page.Children[1].Count);
    }

    [Theory]
    [InlineData("<html>Access denied</html>")]
    [InlineData("[1,2]")]
    [InlineData("{\"results\":[]}")]
    public void An_answer_that_is_not_a_product_list_is_refused(string text) =>
        Assert.Throws<InvalidDataException>(() => CatalogTopics.ParsePage(text, Telegraph, Settings()));

    [Fact]
    public async Task Every_page_is_read_and_a_stamp_met_twice_is_listed_once()
    {
        var fetcher = new ScriptedFetcher((uri, call) => Task.FromResult(Json(uri, call switch
        {
            1 => Page(3, 5, "", Item("United States 1T1", "1T1 - one"), Item("United States 1T2", "1T2 - two")),
            2 => Page(3, 5, "", Item("United States 1T2", "1T2 - two"), Item("Coins CNS1", "Silver dollar")),
            _ => Page(3, 5, "", Item("United States 1T3", "1T3 - three")),
        })));
        var lines = new List<string>();

        var import = await CatalogTopics.ReadAsync(fetcher, Telegraph, Settings(), new InlineProgress(lines.Add), CancellationToken.None);

        Assert.True(import.Ok);
        Assert.Equal(new[] { "1T1", "1T2", "1T3" }, import.Stamps.Select(s => s.Number));
        Assert.Equal(5, import.Items);
        Assert.Equal(1, import.Skipped);
        Assert.Equal(3, fetcher.Calls);
        Assert.Equal(3, lines.Count);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(429)]
    public async Task A_page_that_fails_gives_no_stamps_at_all(int status)
    {
        var fetcher = new ScriptedFetcher((uri, call) => Task.FromResult(call == 1
            ? Json(uri, Page(2, 3, "", Item("United States 1T1", "1T1 - one"), Item("United States 1T2", "1T2 - two")))
            : ScriptedFetcher.Status(uri, status)));

        var import = await CatalogTopics.ReadAsync(fetcher, Telegraph, Settings(), null, CancellationToken.None);

        Assert.False(import.Ok);
        Assert.Contains("page 2", import.Error);
        Assert.Contains(status.ToString(), import.Error);
        Assert.Empty(import.Stamps);
    }

    [Fact]
    public async Task A_garbled_or_empty_middle_page_fails_the_read()
    {
        var garbled = new ScriptedFetcher((uri, call) => Task.FromResult(Json(uri, call == 1 ? Page(2, 3, "", Item("United States 1T1", "1T1 - one")) : "<html>")));
        var empty = new ScriptedFetcher((uri, call) => Task.FromResult(Json(uri, call == 1 ? Page(3, 5, "", Item("United States 1T1", "1T1 - one")) : Page(3, 5, ""))));

        Assert.False((await CatalogTopics.ReadAsync(garbled, Telegraph, Settings(), null, CancellationToken.None)).Ok);
        var import = await CatalogTopics.ReadAsync(empty, Telegraph, Settings(), null, CancellationToken.None);
        Assert.False(import.Ok);
        Assert.Contains("empty", import.Error);
    }

    [Fact]
    public async Task A_topic_with_more_pages_than_allowed_is_refused_not_cut_short()
    {
        var fetcher = new ScriptedFetcher((uri, call) => Task.FromResult(Json(uri, Page(9, 18, "", Item("United States " + call, call + " - stamp")))));

        var import = await CatalogTopics.ReadAsync(fetcher, "US Stamps", Settings(), null, CancellationToken.None);

        Assert.False(import.Ok);
        Assert.Contains("narrower", import.Error);
        Assert.Empty(import.Stamps);
        Assert.Equal(5, fetcher.Calls);
    }

    [Fact]
    public async Task A_topic_with_nothing_in_it_reads_as_empty_without_error()
    {
        var fetcher = new ScriptedFetcher((uri, _) => Task.FromResult(Json(uri, Page(0, 0, ""))));
        var import = await CatalogTopics.ReadAsync(fetcher, "No Such Thing", Settings(), null, CancellationToken.None);
        Assert.True(import.Ok);
        Assert.Empty(import.Stamps);
        Assert.Equal(1, fetcher.Calls);
    }

    [Fact]
    public async Task Cancelling_a_read_throws()
    {
        using var cancel = new CancellationTokenSource();
        var fetcher = new ScriptedFetcher((uri, _) =>
        {
            cancel.Cancel();
            return Task.FromResult(Json(uri, Page(3, 5, "", Item("United States 1T1", "1T1 - one"))));
        });
        var settings = Settings();
        settings.CatalogTopicDelayMs = 60_000;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => CatalogTopics.ReadAsync(fetcher, Telegraph, settings, null, cancel.Token));
    }

    [Fact]
    public async Task Children_come_back_with_the_reason_when_the_catalogue_does_not_answer()
    {
        var down = new ScriptedFetcher((uri, _) => Task.FromResult(ScriptedFetcher.Status(uri, 503)));
        var (topics, error) = await CatalogTopics.ChildrenAsync(down, "US Stamps", Settings(), CancellationToken.None);
        Assert.Empty(topics);
        Assert.Contains("503", error);
    }

    [Fact]
    public void An_update_only_adds_what_the_list_lacks_and_leaves_everything_on_it_alone()
    {
        var existing = new[]
        {
            new WantedStamp { Country = "US", Number = "1T1", Include = true, Notes = "my note" },
            new WantedStamp { Country = "US", Number = "1T2", Include = false },
            new WantedStamp { Country = "US", Number = "1T8", Include = true },    // added by hand from another website, ticked
            new WantedStamp { Country = "US", Number = "1T9", Include = false },   // added by hand, not ticked
        };
        var fresh = new[]
        {
            new WantedStamp { Country = "US", Number = "1T1", Include = false, Notes = "catalogue words" },
            new WantedStamp { Country = "US", Number = "1T2", Include = false },
            new WantedStamp { Country = "US", Number = "1T3", Include = false },
        };

        var change = CatalogTopics.Apply(existing, fresh);

        Assert.Equal(new[] { "1T1", "1T2", "1T8", "1T9", "1T3" }, change.Stamps.Select(s => s.Number));
        Assert.Equal(new[] { true, false, true, false, false }, change.Stamps.Select(s => s.Include));
        Assert.Equal("my note", change.Stamps[0].Notes);
        Assert.Equal(1, change.Added);
        Assert.NotSame(fresh[2], change.Stamps[4]);   // the read itself is not shared with the list
    }

    [Fact]
    public void A_first_read_ticks_nothing()
    {
        var change = CatalogTopics.Apply(Array.Empty<WantedStamp>(), new[] { new WantedStamp { Country = "US", Number = "1T1", Include = false } });
        Assert.False(Assert.Single(change.Stamps).Include);
        Assert.Equal(1, change.Added);
    }

    [Fact]
    public void The_list_name_offered_is_the_topic_marked_as_combined()
    {
        var settings = new AppSettings();
        Assert.Equal("Telegraph - combined", CatalogTopics.ListName(settings, CatalogTopics.NameOf(settings, Telegraph)));
    }

    [Fact]
    public void Default_settings_pass_validation_and_broken_topic_settings_do_not()
    {
        Assert.Empty(ConfigValidator.Validate(new AppConfig()));
        var config = new AppConfig();
        config.Settings.CatalogTopicApiUrlTemplate = "https://example.com/search?x={topic}";
        config.Settings.CatalogTopicNumberPattern = "(";
        config.Settings.CatalogTopicRoots.Clear();
        var errors = ConfigValidator.Validate(config);
        Assert.Contains(errors, e => e.Contains("CatalogTopicApiUrlTemplate"));
        Assert.Contains(errors, e => e.Contains("CatalogTopicNumberPattern"));
        Assert.Contains(errors, e => e.Contains("CatalogTopicRoots"));
    }

    [Fact]
    public void A_list_remembers_its_topic_through_a_save_and_load()
    {
        var home = Path.Combine(Path.GetTempPath(), "sf-cat-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new DataStore(home);
            var config = store.LoadConfig();
            config.Checklists.Add(new WantedList { Name = "Telegraph - combined", CatalogTopic = Telegraph, Editable = true, Stamps = { new WantedStamp { Country = "US", Number = "1T1", Include = false } } });
            store.SaveConfig(config);
            Assert.Equal(Telegraph, new DataStore(home).LoadConfig().Checklists.Single().CatalogTopic);
        }
        finally
        {
            if (Directory.Exists(home)) Directory.Delete(home, true);
        }
    }

    private sealed class InlineProgress : IProgress<string>
    {
        private readonly Action<string> _report;
        public InlineProgress(Action<string> report) => _report = report;
        public void Report(string value) => _report(value);
    }
}

public class StampAvailabilityTests
{
    [Fact]
    public void Counts_are_per_stamp_and_leave_out_duplicates_and_excluded_listings()
    {
        var listings = new[]
        {
            new Listing { Site = "a", ItemKey = "1", WantedKey = "US 1T1", Title = "one" },
            new Listing { Site = "a", ItemKey = "1", WantedKey = "US 1T1", Title = "one again" },
            new Listing { Site = "b", ItemKey = "1", WantedKey = "US 1T1", Title = "other site" },
            new Listing { Site = "a", ItemKey = "1", WantedKey = "US 1T2", Title = "lot for both" },
            new Listing { Site = "a", ItemKey = "7", WantedKey = "US 1T2", Title = "reprint" },
        };

        var counts = StampAvailability.Counts(listings, title => title == "reprint");

        Assert.Equal(2, counts["US 1T1"]);
        Assert.Equal(1, counts["us 1t2"]);
        Assert.False(counts.ContainsKey("US 1T7"));
    }

    [Fact]
    public void A_listing_keeps_its_picture_address_and_does_not_lose_it_to_a_search_without_one()
    {
        var config = Make.Config("65");
        PairOutcome Found(string image) => new()
        {
            Site = "Shop", WantedKey = "US 65", Success = true,
            Items = new[] { new FoundItem("1", "https://shop.test/item/1", "Stamp 1", "$1.00", ImageUrl: image) },
        };

        var first = ResultMerger.Merge(new ResultsFile(), new[] { Found("https://shop.test/p/1.jpg") }, config, Make.T1);
        Assert.Equal("https://shop.test/p/1.jpg", Assert.Single(first.Results.Listings).ImageUrl);

        var second = ResultMerger.Merge(first.Results, new[] { Found("") }, config, Make.T2);
        Assert.Equal("https://shop.test/p/1.jpg", Assert.Single(second.Results.Listings).ImageUrl);

        var third = ResultMerger.Merge(second.Results, new[] { Found("https://shop.test/p/2.jpg") }, config, Make.T2);
        Assert.Equal("https://shop.test/p/2.jpg", Assert.Single(third.Results.Listings).ImageUrl);
    }

    private static readonly string[] Sites = { "ebay.com", "hipstamp.com" };
    private static WantedStamp Stamp(bool include = true) => new() { Country = "US", Number = "1T7", Include = include };

    private static ResultsFile Searched(params string[] sites)
    {
        var results = new ResultsFile();
        foreach (var site in sites) results.Searched[ResultMerger.PairKey(site, Stamp().Key)] = DateTime.UtcNow;
        return results;
    }

    [Fact]
    public void No_listing_after_every_website_answered_is_none_found()
    {
        var availability = StampAvailability.Of(Stamp(), 0, Searched("ebay.com", "HipStamp.com"), Sites);
        Assert.Equal(AvailabilityState.NoneFound, availability.State);
    }

    [Theory]
    [InlineData("")]              // never searched
    [InlineData("ebay.com")]      // one website failed or has not been asked
    public void No_listing_is_unknown_until_every_website_has_answered(string searched) =>
        Assert.Equal(AvailabilityState.Unknown, StampAvailability.Of(Stamp(), 0, Searched(searched.Split(',', StringSplitOptions.RemoveEmptyEntries)), Sites).State);

    [Fact]
    public void One_listing_is_listed_not_none_and_says_whether_every_website_answered()
    {
        var partial = StampAvailability.Of(Stamp(), 1, Searched("ebay.com"), Sites);
        var full = StampAvailability.Of(Stamp(), 1, Searched(Sites), Sites);
        Assert.Equal((AvailabilityState.Listed, 1, false), (partial.State, partial.Listings, partial.EverySiteAsked));
        Assert.Equal((AvailabilityState.Listed, 1, true), (full.State, full.Listings, full.EverySiteAsked));
    }

    [Fact]
    public void An_unticked_stamp_and_a_setup_with_no_website_say_nothing()
    {
        Assert.Equal(AvailabilityState.Unknown, StampAvailability.Of(Stamp(include: false), 0, Searched(Sites), Sites).State);
        Assert.Equal(AvailabilityState.Unknown, StampAvailability.Of(Stamp(), 0, Searched(Sites), Array.Empty<string>()).State);
    }

    [Fact]
    public void Scarcity_order_is_none_found_then_fewest_listings_then_unknown()
    {
        var none = StampAvailability.Of(Stamp(), 0, Searched(Sites), Sites);
        var one = StampAvailability.Of(Stamp(), 1, Searched(Sites), Sites);
        var nine = StampAvailability.Of(Stamp(), 9, Searched(Sites), Sites);
        var unknown = StampAvailability.Of(Stamp(), 0, Searched(), Sites);
        var ordered = new[] { unknown, nine, none, one }.OrderBy(StampAvailability.SortKey).ToArray();
        Assert.Equal(new[] { none, one, nine, unknown }, ordered);
    }
}

public class TextFilterTests
{
    [Theory]
    [InlineData("1881", true)]
    [InlineData("  ", true)]                 // nothing typed shows everything
    [InlineData("rapid 1881", true)]         // every word, any order
    [InlineData("RAPID", true)]              // capitals do not matter
    [InlineData("1T3 us", true)]             // words may sit in different columns
    [InlineData("1881, rapid", true)]        // commas separate words too
    [InlineData("1882", false)]
    [InlineData("1881 atlantic", false)]     // one word missing hides the row
    public void A_row_shows_when_every_word_typed_appears_somewhere_in_it(string typed, bool shown) =>
        Assert.Equal(shown, TextFilter.Matches(typed, "US", "1T3", "1881 5c American Rapid Telegraph Company", null));

    [Fact]
    public void A_row_with_no_text_matches_only_an_empty_search()
    {
        Assert.True(TextFilter.Matches("", null, ""));
        Assert.False(TextFilter.Matches("x", null, ""));
    }
}

public class HipStampClientTests
{
    private const string Key = "test-key-0123456789";

    private sealed class FakeHipStamp : HttpMessageHandler, IHipStampKeySource
    {
        public string? StoredKey = Key;
        public readonly Queue<(System.Net.HttpStatusCode Status, string Body)> Answers = new();
        public readonly List<HttpRequestMessage> Requests = new();

        public string? GetHipStampKey() => StoredKey;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            var (status, body) = Answers.Dequeue();
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    private static AppSettings Settings(int pageSize = 100) =>
        new() { HipStampPageSize = pageSize, HipStampDelayBetweenRequestsMs = 0, DelayBetweenRequestsMs = 0 };

    private static string Listing(string id, string name, string price = "50.00", string currency = "USD", string type = "product",
        string started = "2023-12-21 23:09:20", string urlTail = "") =>
        $"{{\"id\":\"{id}\",\"listing_type\":\"{type}\",\"name\":\"{name}\",\"username\":\"seller{id}\",\"currency\":\"{currency}\"," +
        $"\"current_price\":\"{price}\",\"start_time\":\"{started}\",\"images\":[\"https://img.hip.test/p/{id}.jpg\",\"https://img.hip.test/p/{id}b.jpg\"]," +
        $"\"url\":\"https://www.hipstamp.com/listing/slug-{id}/{id}{urlTail}\",\"sponsored_result\":true," +
        "\"item_specifics_04_condition\":\"mint-nh-\",\"item_specifics_05_stamp_format\":\"single\"}";

    private static string Page(int count, params string[] listings) =>
        $"{{\"count\":{count},\"type\":\"listing\",\"results\":[{string.Join(",", listings)}],\"params\":{{}}}}";

    private static readonly System.Net.HttpStatusCode Ok = System.Net.HttpStatusCode.OK;

    [Fact]
    public async Task Search_sends_the_key_in_a_header_only_and_maps_a_listing()
    {
        var fake = new FakeHipStamp();
        fake.Answers.Enqueue((Ok, Page(1, Listing("45614067", "US #2T1-2T4 MNH &amp; fine", urlTail: "/?sponsored=1"))));
        using var client = new HipStampClient(Settings(), fake, fake);

        var result = await client.SearchAsync("US Scott 2T1", 1, default);

        Assert.True(result.Ok, result.Error);
        var request = Assert.Single(fake.Requests);
        Assert.Equal("https://www.hipstamp.com/api/listings?keywords=US%20Scott%202T1&limit=100&page=1", request.RequestUri!.AbsoluteUri);
        Assert.Equal(Key, Assert.Single(request.Headers.GetValues("X-ApiKey")));
        Assert.DoesNotContain(Key, request.RequestUri.AbsoluteUri);

        var item = Assert.Single(result.Items);
        Assert.Equal("www.hipstamp.com/listing/slug-45614067/45614067", item.ItemKey);   // as read from the web pages
        Assert.Equal("https://www.hipstamp.com/listing/slug-45614067/45614067", item.Url);
        Assert.Equal("US #2T1-2T4 MNH & fine", item.Title);
        Assert.Equal("$50.00", item.Price);
        Assert.Equal("seller45614067", item.Seller);
        Assert.Equal("mint-nh-", item.Condition);
        Assert.Equal("single", item.Format);
        Assert.Equal(new DateTime(2023, 12, 22, 4, 9, 20, DateTimeKind.Utc), item.ListedUtc);
        Assert.Equal("https://img.hip.test/p/45614067.jpg", item.ImageUrl);
    }

    [Fact]
    public void Listing_times_are_US_Eastern_clock_time_summer_and_winter()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(new AppSettings().HipStampTimeZoneId);
        Assert.Equal(new DateTime(2021, 7, 14, 14, 41, 35, DateTimeKind.Utc), HipStampClient.ParseListed("2021-07-14 10:41:35", zone));
        Assert.Equal(new DateTime(2024, 1, 14, 19, 27, 27, DateTimeKind.Utc), HipStampClient.ParseListed("2024-01-14 14:27:27", zone));
        Assert.Null(HipStampClient.ParseListed("", zone));
        Assert.Null(HipStampClient.ParseListed("soon", zone));
    }

    [Fact]
    public async Task Other_currencies_and_auctions_say_so_in_the_price()
    {
        var fake = new FakeHipStamp();
        fake.Answers.Enqueue((Ok, Page(2, Listing("1", "a", "5.00", "EUR"), Listing("2", "b", "0.99", "USD", "auction"))));
        using var client = new HipStampClient(Settings(), fake, fake);

        var result = await client.SearchAsync("x", 1, default);

        Assert.Equal(new[] { "5.00 EUR", "$0.99 (bid)" }, result.Items.Select(i => i.Price));
    }

    [Fact]
    public async Task Reads_further_pages_only_while_there_are_more_and_pages_are_allowed()
    {
        var fake = new FakeHipStamp();
        fake.Answers.Enqueue((Ok, Page(3, Listing("1", "a"), Listing("2", "b"))));
        fake.Answers.Enqueue((Ok, Page(3, Listing("3", "c"), Listing("1", "a"))));
        using var client = new HipStampClient(Settings(pageSize: 2), fake, fake);

        var result = await client.SearchAsync("x", 5, default);

        Assert.True(result.Ok, result.Error);
        Assert.Equal(2, fake.Requests.Count);
        Assert.EndsWith("&limit=2&page=2", fake.Requests[1].RequestUri!.AbsoluteUri);
        Assert.Equal(3, result.Items.Count);   // the listing sent twice is kept once

        var onePage = new FakeHipStamp();
        onePage.Answers.Enqueue((Ok, Page(3, Listing("1", "a"), Listing("2", "b"))));
        using var limited = new HipStampClient(Settings(pageSize: 2), onePage, onePage);
        Assert.Equal(2, (await limited.SearchAsync("x", 1, default)).Items.Count);
        Assert.Single(onePage.Requests);
    }

    [Fact]
    public async Task Without_a_key_nothing_is_sent()
    {
        var fake = new FakeHipStamp { StoredKey = null };
        using var client = new HipStampClient(Settings(), fake, fake);

        var result = await client.SearchAsync("x", 1, default);

        Assert.False(result.Ok);
        Assert.Equal(HipStampClient.NoKeyMessage, result.Error);
        Assert.Empty(fake.Requests);
        Assert.False(client.HasKey);
    }

    [Theory]
    [InlineData(429, true)]
    [InlineData(403, false)]
    [InlineData(500, false)]
    public async Task A_refusal_is_a_failure_that_quotes_the_service_and_never_the_key(int status, bool rateLimited)
    {
        var fake = new FakeHipStamp();
        fake.Answers.Enqueue(((System.Net.HttpStatusCode)status, "{\"errors\":[\"Not today.\"]}"));
        using var client = new HipStampClient(Settings(), fake, fake);

        var result = await client.SearchAsync("x", 1, default);

        Assert.False(result.Ok);
        Assert.Equal(rateLimited, result.RateLimited);
        Assert.Contains(status.ToString(), result.Error);
        Assert.Contains("Not today.", result.Error);
        Assert.DoesNotContain(Key, result.Error);
    }

    [Theory]
    [InlineData("{\"errors\":[\"Broken.\"]}")]
    [InlineData("{\"count\":0}")]
    [InlineData("[]")]
    [InlineData("<html>maintenance</html>")]
    public async Task An_answer_without_a_results_list_is_a_failure_not_an_empty_result(string body)
    {
        var fake = new FakeHipStamp();
        fake.Answers.Enqueue((Ok, body));
        using var client = new HipStampClient(Settings(), fake, fake);

        var result = await client.SearchAsync("x", 1, default);

        Assert.False(result.Ok);   // "nothing for sale" would delete the stamp's saved listings
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task An_empty_results_list_is_a_genuine_nothing_for_sale()
    {
        var fake = new FakeHipStamp();
        fake.Answers.Enqueue((Ok, Page(0)));
        using var client = new HipStampClient(Settings(), fake, fake);

        var result = await client.SearchAsync("x", 1, default);

        Assert.True(result.Ok, result.Error);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task The_runner_searches_a_HipStamp_site_and_drops_listings_that_do_not_name_the_stamp()
    {
        var fake = new FakeHipStamp();
        fake.Answers.Enqueue((Ok, Page(2, Listing("1", "US Officials #O113 Mint"), Listing("2", "US Scott 65 used"))));
        using var client = new HipStampClient(Settings(), fake, fake);
        var site = new SiteConfig { Name = "hipstamp.com", Access = AccessMode.HipStampApi, QueryFormat = "{country} Scott {number}", Enabled = true };

        Assert.True(site.IsSearchable);
        Assert.True(site.IsService);
        Assert.Empty(ConfigValidator.ValidateSite(site));
        var outcome = await new SearchRunner(new SiteAccess(new FakeFetcher(), null, null, client), Settings())
            .SearchPairAsync(site, Make.Stamp("65"), default);

        Assert.True(outcome.Success, outcome.Error);
        Assert.Equal("US Scott 65 used", Assert.Single(outcome.Items).Title);
        Assert.Contains("keywords=US%20Scott%2065", fake.Requests[0].RequestUri!.AbsoluteUri);
    }

    [Fact]
    public async Task Without_the_client_a_HipStamp_site_fails_plainly()
    {
        var site = new SiteConfig { Name = "hipstamp.com", Access = AccessMode.HipStampApi, QueryFormat = "{number}", Enabled = true };
        var outcome = await new SearchRunner(new SiteAccess(new FakeFetcher()), Settings()).SearchPairAsync(site, Make.Stamp("65"), default);
        Assert.False(outcome.Success);
    }

    [Theory]
    [InlineData("http://www.hipstamp.com/api/listings")]
    [InlineData("https://www.hipstamp.com/api/listings?api_key=x")]
    [InlineData("not an address")]
    public void The_search_address_must_be_https_without_a_query(string url)
    {
        var errors = ConfigValidator.ValidateSettings(new AppSettings { HipStampSearchUrl = url });
        Assert.Contains(errors, e => e.Contains("HipStampSearchUrl"));
    }

    [Fact]
    public void Default_HipStamp_settings_are_valid()
    {
        Assert.DoesNotContain(ConfigValidator.ValidateSettings(new AppSettings()), e => e.Contains("HipStamp"));
    }

    [Fact]
    public async Task Research_proposes_the_API_for_HipStamp_when_a_key_is_stored()
    {
        var fake = new FakeHipStamp();
        fake.Answers.Enqueue((Ok, Page(1, Listing("2", "US Scott 65 used"))));
        using var client = new HipStampClient(Settings(), fake, fake);

        var report = await new SiteResearcher(new SiteAccess(new FakeFetcher(), null, null, client), Settings())
            .ResearchAsync("www.hipstamp.com", Make.Stamp("65"), default);

        Assert.True(report.ReadyToUse, report.Text);
        Assert.Equal(AccessMode.HipStampApi, report.Proposal.Access);
        Assert.DoesNotContain(Key, report.Text);
    }
}
