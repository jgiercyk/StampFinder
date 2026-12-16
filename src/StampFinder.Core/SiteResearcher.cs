using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;

namespace StampFinder.Core;

public sealed class ResearchReport
{
    public SiteConfig Proposal { get; init; } = new();

    /// <summary>True only when a search was run and listing links were recognised in its results.</summary>
    public bool ReadyToUse { get; init; }

    public string Text { get; init; } = "";
}

/// <summary>
/// Given a website name or address, visits the site, works out how its search is addressed and
/// what its listing links look like, and writes plain instructions for the user.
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
    private static readonly int[] RefusalStatuses = { 401, 403, 429, 503 };

    private readonly IPageFetcher _fetcher;
    private readonly AppSettings _settings;

    public SiteResearcher(IPageFetcher fetcher, AppSettings settings)
    {
        _fetcher = fetcher;
        _settings = settings;
    }

    public async Task<ResearchReport> ResearchAsync(string input, WantedStamp sample, CancellationToken ct)
    {
        var found = new List<string>();
        var steps = new List<string>();
        var proposal = new SiteConfig { QueryFormat = _settings.DefaultQueryFormat, RequireNumberInTitle = true };

        if (!TryNormalize(input, found, out var homeUri))
        {
            steps.Add("Type the website's address as it appears in your browser, for example  www.example.com");
            return Report(proposal, false, found, steps);
        }
        proposal.Name = DisplayName(homeUri);
        proposal.HomeUrl = homeUri.AbsoluteUri;

        var home = await _fetcher.GetAsync(homeUri, ct).ConfigureAwait(false);
        if (!home.Ok || ListingExtractor.LooksLikeChallengePage(home.Html))
        {
            DescribeUnreachable(homeUri, home, found, steps);
            return Report(proposal, false, found, steps);
        }

        homeUri = home.FinalUri;
        proposal.Name = DisplayName(homeUri);
        proposal.HomeUrl = homeUri.GetLeftPart(UriPartial.Authority) + "/";
        found.Add($"Reached {proposal.HomeUrl} ({home.Describe()}).");

        var homeDocument = ListingExtractor.Parse(home.Html);
        var robots = await LoadRobotsAsync(homeUri, found, ct).ConfigureAwait(false);
        var candidates = await DiscoverSearchTemplatesAsync(homeDocument, home.Html, homeUri, found, ct).ConfigureAwait(false);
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
            var page = await _fetcher.GetAsync(searchUri, ct).ConfigureAwait(false);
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
            return Report(proposal, true, found, steps);
        }

        proposal.SearchUrlTemplate = firstWorkingTemplate ?? "";
        if (disallowed)
        {
            steps.Add("This site's robots.txt asks automated programs not to use its search, so StampFinder leaves it disabled.");
            steps.Add("Look on the site for an official alternative: saved-search e-mail alerts, an RSS feed, or a developer API.");
            steps.Add("If you have the site's permission to search it automatically, fill in Item link pattern (see below), click Test Search, and tick Enabled yourself.");
        }
        else if (refused)
        {
            steps.Add("This site refuses automated searches (it answered with an error or a bot-check page). StampFinder cannot search it directly.");
            steps.Add("Look on the site for an official alternative: saved-search e-mail alerts, an RSS feed, or a developer API.");
            steps.Add("Leave this website disabled, or click Cancel to discard it.");
        }
        else
        {
            if (candidates.Count == 0) found.Add("I could not find a search box or search address on the home page.");
            if (looksScripted) found.Add("The results page is nearly empty without a browser, so the site probably builds its results with JavaScript, which StampFinder cannot run.");
            steps.Add($"In your browser, open {proposal.HomeUrl} and search for:  {query}");
            steps.Add("Copy the address of the results page. Replace the search words in it with {query} and paste it into Search URL template.");
            steps.Add("Open one listing and look at its address. Put the part that every listing shares into Item link pattern, for example  ^/item/\\d+  for addresses like /item/12345.");
            steps.Add("Click Test Search. When it shows real listings, tick Enabled and click OK.");
        }
        return Report(proposal, false, found, steps);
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

    private static void DescribeUnreachable(Uri homeUri, FetchResult home, List<string> found, List<string> steps)
    {
        if (home.Ok || RefusalStatuses.Contains(home.Status))
        {
            found.Add($"{homeUri} answered with {(home.Ok ? "a bot-check page" : home.Describe())}: the site refuses automated visitors.");
            steps.Add("StampFinder cannot search this site directly.");
            steps.Add("Look on the site for an official alternative: saved-search e-mail alerts, an RSS feed, or a developer API.");
            steps.Add("Click Cancel to discard this website, or OK to keep it in the list (disabled) as a reminder.");
        }
        else
        {
            found.Add($"Could not open {homeUri}: {home.Describe()}.");
            steps.Add("Check the spelling, or paste the site's address from your browser, then click Research again.");
            steps.Add("If the address is right, the site or your internet connection may be down; try later.");
        }
    }

    private async Task<RobotsRules> LoadRobotsAsync(Uri homeUri, List<string> found, CancellationToken ct)
    {
        var robotsUri = new Uri(homeUri, "/robots.txt");
        var robots = await _fetcher.GetAsync(robotsUri, ct).ConfigureAwait(false);
        if (robots.Ok && !robots.Html.TrimStart().StartsWith('<'))
        {
            found.Add("Read robots.txt (the site's rules for automated programs).");
            return RobotsRules.Parse(robots.Html);
        }
        found.Add($"No usable robots.txt ({robots.Describe()}); the site states no rules for automated programs.");
        return RobotsRules.Parse("");
    }

    private sealed record Candidate(string Template, string Source);

    private async Task<List<Candidate>> DiscoverSearchTemplatesAsync(
        IHtmlDocument document, string html, Uri homeUri, List<string> found, CancellationToken ct)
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
            var description = await _fetcher.GetAsync(descriptionUri, ct).ConfigureAwait(false);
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

    private static ResearchReport Report(SiteConfig proposal, bool ready, List<string> found, List<string> steps)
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
