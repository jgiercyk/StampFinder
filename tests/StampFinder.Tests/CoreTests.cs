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
        Requested.Add(uri.AbsoluteUri);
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
