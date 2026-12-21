using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;

namespace StampFinder.Core;

public sealed class ResearchReport
{
    public SiteConfig Proposal { get; init; } = new();

    /// <summary>True only when a search was run and listings were recognised in its results.</summary>
    public bool ReadyToUse { get; init; }

    public string Text { get; init; } = "";
}

/// <summary>
/// Given a website name or address, works out how StampFinder can search it and writes plain
/// instructions for the user. eBay is sent to its official API; other sites are tried with a
/// plain request first and, when that is refused or shows nothing, with the built-in browser.
/// </summary>
public sealed class SiteResearcher
{
    private const int MaxCandidates = 4;
    private const int MaxSampleTitles = 5;
    private const int MinLinksWithoutMention = 3;
    private const int MentionWeight = 5;
    private const int MinTextForRenderedPage = 400;

    private static readonly Regex SearchFieldName = new(
        @"^(q|s|k|kw|st|term|text|query|keywords?|_nkw|search.*|.*search(term|text|query)?)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex JsonLdTemplate = new(
        "\"urlTemplate\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.CultureInvariant);
    private static readonly Regex TemplatePlaceholder = new(@"\{[^}]*\}", RegexOptions.CultureInvariant);
    private static readonly Regex OptionalPlaceholder = new(@"\{[^}]*\?\}", RegexOptions.CultureInvariant);
    private static readonly Regex EbayHost = new(@"(^|\.)ebay\.([a-z]{2,3}(\.[a-z]{2})?)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly int[] RefusalStatuses = { 401, 403, 429, 503 };

    // Marketplace IDs as named in eBay's Browse API specification.
    private static readonly Dictionary<string, string> EbayMarketplaces = new(StringComparer.OrdinalIgnoreCase)
    {
        ["com"] = "EBAY_US", ["co.uk"] = "EBAY_GB", ["de"] = "EBAY_DE", ["fr"] = "EBAY_FR", ["it"] = "EBAY_IT",
        ["es"] = "EBAY_ES", ["ie"] = "EBAY_IE", ["at"] = "EBAY_AT", ["be"] = "EBAY_BE", ["ch"] = "EBAY_CH", ["pl"] = "EBAY_PL",
    };

    private readonly SiteAccess _access;
    private readonly AppSettings _settings;

    public SiteResearcher(SiteAccess access, AppSettings settings)
    {
        _access = access;
        _settings = settings;
    }

    public SiteResearcher(IPageFetcher fetcher, AppSettings settings) : this(new SiteAccess(fetcher), settings)
    {
    }

    private enum PassKind { Ready, Disallowed, Refused, NoListings, Unreachable }

    private sealed class Pass
    {
        public PassKind Kind { get; set; } = PassKind.Unreachable;
        public SiteConfig Proposal { get; init; } = new();
        public List<string> Found { get; } = new();
        public List<string> Steps { get; } = new();
    }

    public async Task<ResearchReport> ResearchAsync(string input, WantedStamp sample, CancellationToken ct)
    {
        var intro = new List<string>();
        if (!TryNormalize(input, intro, out var homeUri))
        {
            return Report(new SiteConfig { QueryFormat = _settings.DefaultQueryFormat }, false, intro,
                new List<string> { "Type the website's address as it appears in your browser, for example  www.example.com" });
        }

        var ebay = EbayHost.Match(homeUri.Host);
        if (ebay.Success) return await ResearchEbayAsync(homeUri, ebay.Groups[2].Value, sample, intro, ct).ConfigureAwait(false);

        if (_settings.HipStampHosts.Contains(homeUri.Host, StringComparer.OrdinalIgnoreCase))
        {
            if (_access.HipStamp is { HasKey: true })
                return await ResearchHipStampAsync(homeUri, sample, intro, ct).ConfigureAwait(false);
            intro.Add($"{homeUri.Host} offers an official search service (an API), which is faster and steadier than reading its pages. Ask HipStamp for a key ({_settings.HipStampApiDocsUrl}), store it under File > HipStamp API Key..., and research again. Until then I read its pages:");
        }

        var plain = await RunPassAsync(_access.Http, AccessMode.Http, homeUri, sample, ct).ConfigureAwait(false);
        var worthBrowser = plain.Kind is PassKind.Refused or PassKind.NoListings;
        if (!worthBrowser || _access.Browser is null)
            return Report(plain.Proposal, plain.Kind == PassKind.Ready, intro.Concat(plain.Found), plain.Steps);

        var browser = await RunPassAsync(_access.Browser, AccessMode.Browser, homeUri, sample, ct).ConfigureAwait(false);
        var reason = plain.Kind == PassKind.Refused
            ? "The site refused a plain request"
            : "A plain request showed no listings (the site builds its pages with scripts)";

        if (browser.Kind is PassKind.Ready or PassKind.Disallowed)
        {
            var found = intro.Append($"{reason}, so I loaded it in StampFinder's built-in browser instead. Searches of this site will use the built-in browser.")
                .Concat(browser.Found);
            return Report(browser.Proposal, browser.Kind == PassKind.Ready, found, browser.Steps);
        }

        var both = intro.Concat(plain.Found).Append($"{reason}, so I also tried StampFinder's built-in browser:").Concat(browser.Found);
        var steps = new List<string>();
        if (browser.Kind == PassKind.Refused)
        {
            steps.Add("On the main window choose View > Browser Window, open this site there and pass its check (or sign in) once. The built-in browser remembers it.");
            steps.Add("Then come back and click Research again.");
            steps.Add("If it still fails, look on the site for an official alternative: saved-search e-mail alerts, an RSS feed, or a developer API.");
        }
        else
        {
            steps.AddRange(browser.Steps);
        }
        return Report(browser.Proposal, false, both, steps);
    }

    // ---- eBay ------------------------------------------------------------------------

    private async Task<ResearchReport> ResearchEbayAsync(Uri homeUri, string suffix, WantedStamp sample, List<string> found, CancellationToken ct)
    {
        var known = EbayMarketplaces.TryGetValue(suffix, out var marketplace);
        var proposal = new SiteConfig
        {
            Name = DisplayName(homeUri),
            HomeUrl = homeUri.GetLeftPart(UriPartial.Authority) + "/",
            Access = AccessMode.EbayApi,
            EbayMarketplaceId = known ? marketplace! : _settings.EbayDefaultMarketplaceId,
            QueryFormat = _settings.DefaultQueryFormat,
        };
        var steps = new List<string>();

        found.Add($"{homeUri.Host} is eBay. eBay refuses programs that read its web pages, but it offers an official search service (the Browse API). StampFinder uses that for eBay.");
        found.Add(known
            ? $"eBay marketplace for this address: {proposal.EbayMarketplaceId}."
            : $"I do not know the marketplace code for ebay.{suffix}, so I filled in {proposal.EbayMarketplaceId}. Correct 'eBay marketplace' below if needed.");

        if (_access.Ebay is null || !_access.Ebay.HasCredentials)
        {
            found.Add("No eBay API keys are stored in StampFinder yet, so I could not run a test search.");
            steps.Add($"Create a free developer account at {_settings.EbayDeveloperSiteUrl} (this is separate from your eBay buying account).");
            steps.Add($"On the Application Keys page ({_settings.EbayKeysPageUrl}) create a Production keyset.");
            steps.Add("eBay only activates a production keyset after you subscribe to, or opt out of, 'Marketplace Account Deletion' notifications: click Notifications next to your App ID. StampFinder keeps only public listing titles, prices and links, no eBay user data, so the opt-out ('Not persisting eBay data', then the exemption form) is the fitting choice.");
            steps.Add("Click OK here to keep this website in the list (it stays disabled for now).");
            steps.Add("On the main window choose File > eBay API Keys... and paste the App ID (Client ID) and Cert ID (Client Secret). The secret is stored encrypted for your Windows account.");
            steps.Add("Select this website, click Edit..., then Test Search. When it shows listings, tick Enabled and click OK.");
            return Report(proposal, false, found, steps);
        }

        var query = SearchUrlBuilder.BuildQuery(proposal.QueryFormat, sample);
        var result = await _access.Ebay.SearchAsync(query, proposal.EbayMarketplaceId, "", 1, ct).ConfigureAwait(false);
        if (!result.Ok)
        {
            found.Add($"A test search for \"{query}\" FAILED: {result.Error}");
            steps.Add("Check the keys under File > eBay API Keys... (they must be the Production App ID and Cert ID, not Sandbox).");
            steps.Add($"Check on {_settings.EbayKeysPageUrl} that the production keyset is active (see the Marketplace Account Deletion notice there).");
            steps.Add("Then click Test Search.");
            return Report(proposal, false, found, steps);
        }

        var matching = result.Items.Where(i => ScottNumber.IsMentionedIn(i.Title, sample.Number)).ToList();
        found.Add($"A test search for \"{query}\" returned {result.Items.Count} listing(s); {matching.Count} mention {sample.Number} in the title.");
        foreach (var item in (matching.Count > 0 ? matching : result.Items).Take(MaxSampleTitles))
            found.Add($"  - {Shorten(item.Title)} {item.Price}".TrimEnd());
        steps.Add("If the sample listings look right: tick Enabled, click OK, then use Search Now on the main window.");
        steps.Add($"Each search reads up to {_settings.EbayPageSize} listings per stamp; raise Max pages to read more.");
        steps.Add("Optional: put an eBay category number in 'eBay category' to search only that category.");
        return Report(proposal, true, found, steps);
    }

    // ---- HipStamp ---------------------------------------------------------------------

    private async Task<ResearchReport> ResearchHipStampAsync(Uri homeUri, WantedStamp sample, List<string> found, CancellationToken ct)
    {
        var proposal = new SiteConfig
        {
            Name = DisplayName(homeUri),
            HomeUrl = homeUri.GetLeftPart(UriPartial.Authority) + "/",
            Access = AccessMode.HipStampApi,
            QueryFormat = _settings.DefaultQueryFormat,
        };
        var steps = new List<string>();
        found.Add($"{homeUri.Host} is HipStamp, and a HipStamp API key is stored. StampFinder uses HipStamp's official search service for it.");

        var query = SearchUrlBuilder.BuildQuery(proposal.QueryFormat, sample);
        var result = await _access.HipStamp!.SearchAsync(query, 1, ct).ConfigureAwait(false);
        if (!result.Ok)
        {
            found.Add($"A test search for \"{query}\" FAILED: {result.Error}");
            steps.Add("Check the key under File > HipStamp API Key..., then click Test Search.");
            return Report(proposal, false, found, steps);
        }

        var matching = result.Items.Where(i => ScottNumber.IsMentionedIn(i.Title, sample.Number)).ToList();
        found.Add($"A test search for \"{query}\" returned {result.Items.Count} listing(s); {matching.Count} mention {sample.Number} in the title.");
        foreach (var item in (matching.Count > 0 ? matching : result.Items).Take(MaxSampleTitles))
            found.Add($"  - {Shorten(item.Title)} {item.Price}".TrimEnd());
        steps.Add("If the sample listings look right: tick Enabled, click OK, then use Search Now on the main window.");
        steps.Add($"Each search reads up to {_settings.HipStampPageSize} listings per stamp; raise Max pages to read more.");
        return Report(proposal, true, found, steps);
    }

    // ---- ordinary websites -----------------------------------------------------------

    private async Task<Pass> RunPassAsync(IPageFetcher fetcher, AccessMode mode, Uri homeUri, WantedStamp sample, CancellationToken ct)
    {
        var pass = new Pass
        {
            Proposal =
            {
                Name = DisplayName(homeUri),
                HomeUrl = homeUri.AbsoluteUri,
                Access = mode,
                QueryFormat = _settings.DefaultQueryFormat,
            },
        };
        var proposal = pass.Proposal;
        var found = pass.Found;
        var steps = pass.Steps;

        var home = await fetcher.GetAsync(homeUri, ct).ConfigureAwait(false);
        if (!home.Ok || ListingExtractor.LooksLikeChallengePage(home.Html))
        {
            pass.Kind = DescribeUnreachable(homeUri, home, found, steps);
            return pass;
        }

        homeUri = home.FinalUri;
        proposal.Name = DisplayName(homeUri);
        proposal.HomeUrl = homeUri.GetLeftPart(UriPartial.Authority) + "/";
        found.Add($"Reached {proposal.HomeUrl} ({home.Describe()}).");

        var homeDocument = ListingExtractor.Parse(home.Html);
        var robots = await LoadRobotsAsync(fetcher, homeUri, found, ct).ConfigureAwait(false);
        var candidates = await DiscoverSearchTemplatesAsync(fetcher, homeDocument, home.Html, homeUri, found, ct).ConfigureAwait(false);
        var homeLinks = LinksOn(homeDocument, homeUri).Select(l => l.Uri.AbsoluteUri).ToHashSet();

        var query = SearchUrlBuilder.BuildQuery(proposal.QueryFormat, sample);
        string? firstWorkingTemplate = null;
        var refused = false;
        var disallowed = false;
        var looksScripted = false;

        foreach (var candidate in candidates.Take(MaxCandidates))
        {
            var probe = new SiteConfig { SearchUrlTemplate = candidate.Template, QueryFormat = proposal.QueryFormat };
            Uri searchUri;
            try { searchUri = SearchUrlBuilder.Build(probe, sample, 1); }
            catch (UriFormatException) { continue; }

            if (!robots.IsAllowed(searchUri.PathAndQuery))
            {
                found.Add($"Search address from {candidate.Source}: {candidate.Template}");
                found.Add($"  robots.txt asks automated programs NOT to fetch {searchUri.AbsolutePath}, so I did not test it.");
                disallowed = true;
                firstWorkingTemplate ??= candidate.Template;
                continue;
            }

            await Task.Delay(_settings.DelayBetweenRequestsMs, ct).ConfigureAwait(false);
            var page = await fetcher.GetAsync(searchUri, ct).ConfigureAwait(false);
            if (!page.Ok || ListingExtractor.LooksLikeChallengePage(page.Html))
            {
                var why = page.Ok ? "a bot-check page" : page.Describe();
                found.Add($"Search address from {candidate.Source}: {candidate.Template}");
                found.Add($"  A test search for \"{query}\" got {why}.");
                refused |= page.Ok || RefusalStatuses.Contains(page.Status);
                continue;
            }

            firstWorkingTemplate ??= candidate.Template;
            var document = ListingExtractor.Parse(page.Html);
            var pattern = FindListingPattern(document, page.FinalUri, homeLinks, sample.Number);
            if (pattern is null)
            {
                found.Add($"Search address from {candidate.Source}: {candidate.Template}");
                found.Add($"  A test search for \"{query}\" loaded, but I could not recognise listing links in it.");
                looksScripted |= (document.Body?.TextContent.Trim().Length ?? 0) < MinTextForRenderedPage;
                continue;
            }

            proposal.SearchUrlTemplate = candidate.Template;
            proposal.ItemLinkPattern = pattern;
            var items = ListingExtractor.Extract(document, page.FinalUri, ConfigValidator.CompileItemPattern(pattern));
            var matching = items.Where(i => ScottNumber.IsMentionedIn(i.Title, sample.Number)).ToList();

            found.Add($"Search address (from {candidate.Source}): {candidate.Template}");
            found.Add($"A test search for \"{query}\" returned {items.Count} listing link(s); {matching.Count} mention {sample.Number} in the title.");
            found.Add($"Listing links look like: {pattern}");
            foreach (var item in (matching.Count > 0 ? matching : items).Take(MaxSampleTitles))
                found.Add($"  - {Shorten(item.Title)} {item.Price}".TrimEnd());

            steps.Add("Read the sample listings above. They should be individual stamps for sale, not categories or menus.");
            steps.Add("If they look right: tick Enabled, click OK, then use Search Now on the main window.");
            steps.Add("If they look wrong: click Test Search after adjusting Item link pattern (a regular expression matched against the part of a listing's address after the site name).");
            if (matching.Count == 0)
                steps.Add($"None of the sample titles mention {sample.Number}. Either the site has none for sale right now, or its titles do not include Scott numbers - in that case untick 'Listing title must contain the Scott number'.");
            steps.Add("Only the first page of results is read. If the site adds a page number to the address when you go to page 2, put {page} in that spot of the Search URL template and raise Max pages.");
            pass.Kind = PassKind.Ready;
            return pass;
        }

        proposal.SearchUrlTemplate = firstWorkingTemplate ?? "";
        if (disallowed)
        {
            pass.Kind = PassKind.Disallowed;
            steps.Add("This site's robots.txt asks automated programs not to use its search, so StampFinder leaves it disabled.");
            steps.Add("Look on the site for an official alternative: saved-search e-mail alerts, an RSS feed, or a developer API.");
            steps.Add("If you have the site's permission to search it automatically, fill in Item link pattern (the part of the address every listing shares, for example  ^/item/\\d+), click Test Search, and tick Enabled yourself.");
        }
        else if (refused)
        {
            pass.Kind = PassKind.Refused;
            steps.Add("This site refuses automated searches (it answered with an error or a bot-check page).");
            steps.Add("Look on the site for an official alternative: saved-search e-mail alerts, an RSS feed, or a developer API.");
            steps.Add("Leave this website disabled, or click Cancel to discard it.");
        }
        else
        {
            pass.Kind = PassKind.NoListings;
            if (candidates.Count == 0) found.Add("I could not find a search box or search address on the home page.");
            if (looksScripted) found.Add("The results page is nearly empty, so the site probably builds its results with scripts.");
            steps.Add($"In your browser, open {proposal.HomeUrl} and search for:  {query}");
            steps.Add("Copy the address of the results page. Replace the search words in it with {query} and paste it into Search URL template.");
            steps.Add("Open one listing and look at its address. Put the part that every listing shares into Item link pattern, for example  ^/item/\\d+  for addresses like /item/12345.");
            steps.Add("Click Test Search. When it shows real listings, tick Enabled and click OK.");
        }
        return pass;
    }

    private static bool TryNormalize(string input, List<string> found, out Uri uri)
    {
        uri = null!;
        var original = (input ?? "").Trim();
        var text = original;
        if (text.Length == 0)
        {
            found.Add("No website name was given.");
            return false;
        }

        if (!text.Contains("://"))
        {
            if (!text.Contains('.'))
            {
                text = "www." + text.Replace(" ", "").ToLowerInvariant() + ".com";
                found.Add($"\"{original}\" is a name, not an address, so I guessed {text}. If that is the wrong site, type its full address and research again.");
            }
            text = "https://" + text;
        }

        if (SearchUrlBuilder.IsHttpUrl(text, out uri)) return true;
        found.Add($"\"{original}\" is not a usable web address.");
        return false;
    }

    private static string DisplayName(Uri uri) =>
        uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;

    private static PassKind DescribeUnreachable(Uri homeUri, FetchResult home, List<string> found, List<string> steps)
    {
        if (home.Ok || RefusalStatuses.Contains(home.Status))
        {
            found.Add($"{homeUri} answered with {(home.Ok ? "a bot-check page" : home.Describe())}: the site refuses automated visitors.");
            steps.Add("StampFinder cannot search this site directly.");
            steps.Add("Look on the site for an official alternative: saved-search e-mail alerts, an RSS feed, or a developer API.");
            steps.Add("Click Cancel to discard this website, or OK to keep it in the list (disabled) as a reminder.");
            return PassKind.Refused;
        }

        found.Add($"Could not open {homeUri}: {home.Describe()}.");
        steps.Add("Check the spelling, or paste the site's address from your browser, then click Research again.");
        steps.Add("If the address is right, the site or your internet connection may be down; try later.");
        return PassKind.Unreachable;
    }

    private static async Task<RobotsRules> LoadRobotsAsync(IPageFetcher fetcher, Uri homeUri, List<string> found, CancellationToken ct)
    {
        var robots = await fetcher.GetAsync(new Uri(homeUri, "/robots.txt"), ct).ConfigureAwait(false);
        if (robots.Ok)
        {
            // The built-in browser hands back the text file wrapped in a page; unwrap it.
            var text = robots.Html.TrimStart().StartsWith('<')
                ? ListingExtractor.Parse(robots.Html).Body?.TextContent ?? ""
                : robots.Html;
            if (text.Contains("user-agent", StringComparison.OrdinalIgnoreCase))
            {
                found.Add("Read robots.txt (the site's rules for automated programs).");
                return RobotsRules.Parse(text);
            }
        }
        found.Add($"No usable robots.txt ({robots.Describe()}); the site states no rules for automated programs.");
        return RobotsRules.Parse("");
    }

    private sealed record Candidate(string Template, string Source);

    private static async Task<List<Candidate>> DiscoverSearchTemplatesAsync(
        IPageFetcher fetcher, IHtmlDocument document, string html, Uri homeUri, List<string> found, CancellationToken ct)
    {
        var candidates = new List<Candidate>();
        void Add(string? template, string source)
        {
            if (template is null) return;
            var probe = template.Replace(SearchUrlBuilder.QueryToken, "x");
            if (!template.Contains(SearchUrlBuilder.QueryToken) || !SearchUrlBuilder.IsHttpUrl(probe, out _)) return;
            if (candidates.All(c => c.Template != template)) candidates.Add(new Candidate(template, source));
        }

        foreach (var form in document.QuerySelectorAll("form"))
            Add(TemplateFromForm(form, homeUri), "the site's search box");

        foreach (Match match in JsonLdTemplate.Matches(html))
        {
            var raw = match.Groups[1].Value.Replace("\\/", "/");
            if (Uri.TryCreate(homeUri, TemplatePlaceholder.Replace(raw, SearchUrlBuilder.QueryToken, 1), out var absolute))
                Add(Uri.UnescapeDataString(absolute.AbsoluteUri).Replace(" ", "%20"), "the site's published search description");
        }

        var openSearch = document.QuerySelector("link[rel='search'][href]")?.GetAttribute("href");
        if (ListingExtractor.TryResolve(homeUri, openSearch, out var descriptionUri))
        {
            var description = await fetcher.GetAsync(descriptionUri, ct).ConfigureAwait(false);
            if (description.Ok) Add(TemplateFromOpenSearch(description.Html), "the site's OpenSearch description");
        }

        if (candidates.Count == 0)
        {
            found.Add("The home page does not show how its search is addressed; trying the two most common forms.");
            var root = homeUri.GetLeftPart(UriPartial.Authority);
            Add(root + "/search?q=" + SearchUrlBuilder.QueryToken, "a common convention (/search?q=)");
            Add(root + "/?s=" + SearchUrlBuilder.QueryToken, "a common convention (/?s=)");
        }
        return candidates;
    }

    private static string? TemplateFromForm(IElement form, Uri pageUri)
    {
        var method = form.GetAttribute("method");
        if (!string.IsNullOrEmpty(method) && !method.Equals("get", StringComparison.OrdinalIgnoreCase)) return null;

        var field = form.QuerySelectorAll("input[name]").FirstOrDefault(input =>
        {
            var type = (input.GetAttribute("type") ?? "text").ToLowerInvariant();
            return type == "search" || (type == "text" && SearchFieldName.IsMatch(input.GetAttribute("name")!));
        });
        if (field is null) return null;
        if (!ListingExtractor.TryResolve(pageUri, form.GetAttribute("action") ?? pageUri.AbsoluteUri, out var action)) return null;

        var parameters = form.QuerySelectorAll("input[type='hidden'][name]")
            .Where(h => !string.IsNullOrEmpty(h.GetAttribute("value")))
            .Select(h => Uri.EscapeDataString(h.GetAttribute("name")!) + "=" + Uri.EscapeDataString(h.GetAttribute("value") ?? ""))
            .Append(Uri.EscapeDataString(field.GetAttribute("name")!) + "=" + SearchUrlBuilder.QueryToken);

        var address = action.GetLeftPart(UriPartial.Path);
        var existing = action.Query.TrimStart('?');
        return address + "?" + (existing.Length > 0 ? existing + "&" : "") + string.Join("&", parameters);
    }

    private static string? TemplateFromOpenSearch(string xml)
    {
        try
        {
            var template = XDocument.Parse(xml).Descendants()
                .Where(e => e.Name.LocalName == "Url" && ((string?)e.Attribute("type") ?? "").Contains("html"))
                .Select(e => (string?)e.Attribute("template"))
                .FirstOrDefault(t => t is not null && t.Contains("{searchTerms}"));
            if (template is null) return null;
            template = template.Replace("{searchTerms}", SearchUrlBuilder.QueryToken);
            return OptionalPlaceholder.Replace(template, "");
        }
        catch (System.Xml.XmlException)
        {
            return null; // a malformed description simply yields no candidate; other discovery routes still run
        }
    }

    private static IEnumerable<(Uri Uri, string Text)> LinksOn(IHtmlDocument document, Uri pageUri)
    {
        foreach (var anchor in document.QuerySelectorAll("a[href]"))
            if (ListingExtractor.TryResolve(pageUri, anchor.GetAttribute("href"), out var uri))
                yield return (uri, ListingExtractor.AnchorText(anchor));
    }

    /// <summary>
    /// Listing links are the links that only appear after searching, share one address shape,
    /// and (ideally) mention the number searched for.
    /// </summary>
    private static string? FindListingPattern(IHtmlDocument document, Uri pageUri, HashSet<string> homeLinks, string sampleNumber)
    {
        var groups = new Dictionary<string, (HashSet<string> Urls, HashSet<string> Mentioning)>();
        foreach (var (uri, text) in LinksOn(document, pageUri))
        {
            if (homeLinks.Contains(uri.AbsoluteUri)) continue;
            var shape = LinkShape.PatternFor(uri);
            if (shape is null) continue;
            if (!groups.TryGetValue(shape, out var group))
                groups[shape] = group = (new HashSet<string>(), new HashSet<string>());
            var address = uri.GetLeftPart(UriPartial.Query);
            group.Urls.Add(address);
            if (ScottNumber.IsMentionedIn(text, sampleNumber)) group.Mentioning.Add(address);
        }

        return groups
            .Where(g => g.Value.Mentioning.Count > 0 || g.Value.Urls.Count >= MinLinksWithoutMention)
            .OrderByDescending(g => g.Value.Mentioning.Count * MentionWeight + g.Value.Urls.Count)
            .Select(g => g.Key)
            .FirstOrDefault();
    }

    private static string Shorten(string title) => title.Length <= 90 ? title : title[..87] + "...";

    private static ResearchReport Report(SiteConfig proposal, bool ready, IEnumerable<string> found, List<string> steps)
    {
        var text = new StringBuilder();
        text.AppendLine("WHAT I FOUND");
        foreach (var line in found) text.AppendLine(line.StartsWith("  ") ? line : "* " + line);
        text.AppendLine();
        text.AppendLine("HOW TO PROCEED");
        for (var i = 0; i < steps.Count; i++) text.AppendLine($"{i + 1}. {steps[i]}");
        return new ResearchReport { Proposal = proposal, ReadyToUse = ready, Text = text.ToString() };
    }
}
