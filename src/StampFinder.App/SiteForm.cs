using System.Text;
using StampFinder.Core;

namespace StampFinder.App;

/// <summary>
/// Add or edit one website: research it by name, read the instructions, adjust, test, save.
/// Nothing is written to disk here; the caller saves <see cref="Result"/> when the dialog returns OK.
/// </summary>
public partial class SiteForm : Form
{
    private const int MaxTestTitles = 15;

    private readonly AppSettings _settings;
    private readonly WantedStamp _sample;
    private readonly IPageFetcher _fetcher;
    private readonly HashSet<string> _otherNames;
    private readonly CancellationTokenSource _closing = new();
    private string _homeUrl;
    private string _notes;

    public SiteForm(SiteConfig site, AppSettings settings, WantedStamp sample, IPageFetcher fetcher, IEnumerable<string> otherNames)
    {
        InitializeComponent();
        _settings = settings;
        _sample = sample;
        _fetcher = fetcher;
        _otherNames = new HashSet<string>(otherNames, StringComparer.OrdinalIgnoreCase);
        _homeUrl = site.HomeUrl;
        _notes = site.Notes;
        Result = site;

        pagesBox.Maximum = ConfigValidator.MaxPagesLimit;
        websiteBox.Text = site.HomeUrl;
        ShowFields(site);
        reportBox.Text = site.Name.Length == 0
            ? "Type the website's name or address above (for example  brixtonchrome  or  www.example.com) and click Research." +
              Environment.NewLine + Environment.NewLine +
              "StampFinder will visit the site, work out how to search it, and tell you here what to do next."
            : "Click Research to examine this website again, or Test Search to try the settings below." +
              (site.Notes.Length > 0 ? Environment.NewLine + Environment.NewLine + "Last research:" + Environment.NewLine + site.Notes : "");
    }

    public SiteConfig Result { get; private set; }

    private void ShowFields(SiteConfig site)
    {
        nameBox.Text = site.Name;
        templateBox.Text = site.SearchUrlTemplate;
        queryBox.Text = site.QueryFormat;
        patternBox.Text = site.ItemLinkPattern;
        pagesBox.Value = Math.Clamp(site.MaxPages, (int)pagesBox.Minimum, (int)pagesBox.Maximum);
        requireNumberBox.Checked = site.RequireNumberInTitle;
        enabledBox.Checked = site.Enabled;
    }

    private SiteConfig ReadFields() => new()
    {
        Name = nameBox.Text.Trim(),
        HomeUrl = _homeUrl.Length > 0 ? _homeUrl : websiteBox.Text.Trim(),
        SearchUrlTemplate = templateBox.Text.Trim(),
        QueryFormat = queryBox.Text.Trim(),
        ItemLinkPattern = patternBox.Text.Trim(),
        MaxPages = (int)pagesBox.Value,
        RequireNumberInTitle = requireNumberBox.Checked,
        Enabled = enabledBox.Checked,
        Notes = _notes,
    };

    private async void researchButton_Click(object sender, EventArgs e)
    {
        SetBusy(true);
        reportBox.Text = $"Researching {websiteBox.Text.Trim()} - visiting the site and running one test search for {_sample.Key}. This can take a little while...";
        try
        {
            var report = await new SiteResearcher(_fetcher, _settings).ResearchAsync(websiteBox.Text, _sample, _closing.Token);
            if (IsDisposed) return;

            var proposal = report.Proposal;
            if (nameBox.Text.Trim().Length > 0) proposal.Name = nameBox.Text.Trim();
            _homeUrl = proposal.HomeUrl;
            _notes = report.Text;
            ShowFields(proposal);
            reportBox.Text = report.Text;
        }
        catch (OperationCanceledException)
        {
            // The dialog was closed mid-research; there is nobody left to report to.
        }
        finally
        {
            if (!IsDisposed) SetBusy(false);
        }
    }

    private async void testButton_Click(object sender, EventArgs e)
    {
        var site = ReadFields();
        site.Enabled = false;
        var errors = ConfigValidator.ValidateSite(site);
        if (!site.IsSearchable) errors.Add("Fill in Search URL template and Item link pattern first (Research can do this for you).");
        if (errors.Count > 0)
        {
            reportBox.Text = "CANNOT TEST YET" + Environment.NewLine + "* " + string.Join(Environment.NewLine + "* ", errors);
            return;
        }

        SetBusy(true);
        var address = SearchUrlBuilder.Build(site, _sample, 1);
        reportBox.Text = $"Testing: {address}";
        try
        {
            var outcome = await new SearchRunner(_fetcher, _settings).SearchPairAsync(site, _sample, _closing.Token);
            if (IsDisposed) return;
            reportBox.Text = DescribeTest(site, address, outcome);
        }
        catch (OperationCanceledException)
        {
            // The dialog was closed mid-test; there is nobody left to report to.
        }
        finally
        {
            if (!IsDisposed) SetBusy(false);
        }
    }

    private string DescribeTest(SiteConfig site, Uri address, PairOutcome outcome)
    {
        var text = new StringBuilder();
        text.AppendLine($"TEST SEARCH for {_sample.Key}");
        text.AppendLine($"Address: {address}");
        text.AppendLine();
        if (!outcome.Success)
        {
            text.AppendLine("FAILED: " + outcome.Error);
            text.AppendLine("Nothing was saved. Correct the settings below or click Research.");
            return text.ToString();
        }

        text.AppendLine($"{outcome.Items.Count} listing(s) found:");
        foreach (var item in outcome.Items.Take(MaxTestTitles))
            text.AppendLine($"  - {item.Title} {item.Price}".TrimEnd());
        if (outcome.Items.Count > MaxTestTitles) text.AppendLine($"  ... and {outcome.Items.Count - MaxTestTitles} more.");
        if (outcome.Items.Count == 0)
        {
            text.AppendLine();
            text.AppendLine(site.RequireNumberInTitle
                ? $"Either the site has no {_sample.Key} for sale, the item link pattern matches nothing, or its titles do not mention the Scott number (try unticking 'Listing title must contain the Scott number' and test again)."
                : "Either the site has nothing for this search or the item link pattern matches nothing on its results page.");
        }
        else
        {
            text.AppendLine();
            text.AppendLine("If these are real listings, tick Enabled and click OK.");
        }
        return text.ToString();
    }

    private void okButton_Click(object sender, EventArgs e)
    {
        var site = ReadFields();
        var errors = ConfigValidator.ValidateSite(site);
        if (_otherNames.Contains(site.Name)) errors.Add($"There is already a website named {site.Name}.");
        if (errors.Count > 0)
        {
            MessageBox.Show(this, string.Join("\n", errors), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Result = site;
        DialogResult = DialogResult.OK;
    }

    private void SetBusy(bool busy)
    {
        researchButton.Enabled = testButton.Enabled = okButton.Enabled = !busy;
        UseWaitCursor = busy;
    }

    private void SiteForm_FormClosed(object sender, FormClosedEventArgs e)
    {
        _closing.Cancel();
        _closing.Dispose();
    }
}
