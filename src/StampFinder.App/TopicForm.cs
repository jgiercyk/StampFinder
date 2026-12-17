using System.Diagnostics;
using StampFinder.Core;

namespace StampFinder.App;

/// <summary>
/// Suggests stamps for a topic: the user picks a topic name (from the public topic index) or
/// types one, the catalogue is searched for the topic's words, and the stamps it lists can be
/// ticked and added to the wanted list. Everything runs on the UI thread; the page reads are awaited.
/// </summary>
public partial class TopicForm : Form
{
    private const string AlreadyWanted = "On your list";
    private const string NoEbayTopic = "(none)";
    private const int NotesMaxLength = 200;   // the wanted list's Notes box holds this much

    private readonly AppSettings _settings;
    private readonly DataStore _store;
    private readonly Func<Uri, CancellationToken, Task<FetchResult>> _fetch;
    private readonly EbayClient _ebay;
    private readonly Func<string, bool> _isWanted;
    private readonly Func<IReadOnlyList<WantedStamp>, bool> _add;
    private readonly CancellationTokenSource _closing = new();
    private bool _busy;

    public TopicForm(AppSettings settings, DataStore store, Func<Uri, CancellationToken, Task<FetchResult>> fetch, EbayClient ebay,
        Func<string, bool> isWanted, Func<IReadOnlyList<WantedStamp>, bool> add)
    {
        InitializeComponent();
        _settings = settings;
        _store = store;
        _fetch = fetch;
        _ebay = ebay;
        ebayTopicBox.Items.Add(NoEbayTopic);
        ebayTopicBox.SelectedIndex = 0;
        _isWanted = isWanted;
        _add = add;
        Theme.StylePrimary(findButton, Theme.SearchGlyph);
        Theme.StyleSecondary(addButton);
        Theme.StyleSecondary(closeButton);
        Theme.StyleSecondary(tickAllButton);
        Theme.StyleGrid(grid);
        numberColumn.LinkColor = refreshTopicsLink.LinkColor = Theme.Accent;
        hintLabel.ForeColor = statusLabel.ForeColor = ebayHintLabel.ForeColor = Theme.MutedText;
        BackColor = Theme.Surface;
        ShowTopics(store.LoadTopics());
        UpdateButtons();
    }

    private async void TopicForm_Shown(object sender, EventArgs e)
    {
        if (topicBox.Items.Count == 0) await ReadTopicIndexAsync();
        await ReadEbayTopicsAsync();
    }

    /// <summary>Fills the eBay topic box with the topics eBay offers for the stamp category; it stays at "(none)" without keys or on failure.</summary>
    private async Task ReadEbayTopicsAsync()
    {
        if (!_ebay.HasCredentials)
        {
            ebayHintLabel.Text = "eBay keys are not set (File > eBay API Keys...), so only the catalogue is searched.";
            ebayTopicBox.Enabled = false;
            return;
        }
        try
        {
            var result = await _ebay.TopicsAsync(_settings.EbayDefaultMarketplaceId, _settings.EbayTopicCategoryId, _settings.EbayTopicAspectName, _closing.Token);
            if (!result.Ok)
            {
                ebayHintLabel.Text = "eBay's topics could not be read: " + result.Error;
                return;
            }
            var names = result.Topics.Select(t => t.Name)
                .Where(n => !_settings.EbayTopicIgnoredValues.Contains(n, StringComparer.OrdinalIgnoreCase)).ToArray();
            ebayTopicBox.Items.AddRange(names.Cast<object>().ToArray());
            ebayHintLabel.Text = $"eBay sellers file US stamps under {names.Length} topics; the nearest one is picked for you.";
            PickEbayTopic();
        }
        catch (OperationCanceledException)
        {
            // The window is closing.
        }
    }

    /// <summary>Chooses the eBay topic the search words point at, or "(none)".</summary>
    private void PickEbayTopic()
    {
        if (ebayTopicBox.Items.Count <= 1) return;
        var match = TopicSuggester.MatchingTopic(TopicSuggester.SplitKeywords(keywordsBox.Text), ebayTopicBox.Items.Cast<string>().Skip(1));
        ebayTopicBox.SelectedIndex = match is null ? 0 : ebayTopicBox.Items.IndexOf(match);
    }

    private string EbayTopic => ebayTopicBox.SelectedIndex > 0 ? (string)ebayTopicBox.SelectedItem : "";

    private void ShowTopics(IReadOnlyList<string> topics)
    {
        topicBox.BeginUpdate();
        topicBox.Items.Clear();
        topicBox.Items.AddRange(topics.Cast<object>().ToArray());
        topicBox.EndUpdate();
    }

    private async void refreshTopicsLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) => await ReadTopicIndexAsync();

    /// <summary>Reads the topic names from the public index and remembers them for next time.</summary>
    private async Task ReadTopicIndexAsync()
    {
        if (_busy) return;
        SetBusy(true, "Reading the topic list...");
        try
        {
            var page = await _fetch(new Uri(_settings.TopicIndexUrl), _closing.Token);
            if (!page.Ok)
            {
                statusLabel.Text = $"The topic list could not be read ({page.Describe()}). You can still type a topic.";
                return;
            }
            var topics = TopicSuggester.TopicNames(page.Html, _settings).ToList();
            if (topics.Count == 0)
            {
                statusLabel.Text = "No topic names were found on the topic list page. You can still type a topic.";
                return;
            }
            ShowTopics(topics);
            statusLabel.Text = $"{topics.Count} topics read. Pick one, or type your own.";
            try
            {
                _store.SaveTopics(topics);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                statusLabel.Text += "  (They could not be remembered: " + ex.Message + ")";
            }
        }
        catch (OperationCanceledException)
        {
            // The window is closing.
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void topicBox_TextChanged(object sender, EventArgs e)
    {
        keywordsBox.Text = string.Join(", ", TopicSuggester.KeywordsFor(topicBox.Text, _settings));
        PickEbayTopic();
        UpdateButtons();
    }

    private void keywordsBox_TextChanged(object sender, EventArgs e) => UpdateButtons();

    private void keywordsBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter || !findButton.Enabled) return;
        e.SuppressKeyPress = true;
        findButton_Click(sender, e);
    }

    private async void findButton_Click(object sender, EventArgs e)
    {
        if (_busy) return;
        var keywords = TopicSuggester.SplitKeywords(keywordsBox.Text);
        var ebayTopic = EbayTopic;
        if (keywords.Count == 0 && ebayTopic.Length == 0) return;

        grid.Rows.Clear();
        SetBusy(true, "Searching...");
        var found = new Dictionary<string, DataGridViewRow>(StringComparer.OrdinalIgnoreCase);
        var problems = new List<string>();
        try
        {
            foreach (var keyword in keywords)
            {
                for (var page = 1; page <= _settings.TopicMaxPagesPerKeyword; page++)
                {
                    statusLabel.Text = $"Searching for \"{keyword}\", page {page}...";
                    var result = await _fetch(TopicSuggester.PageUrl(_settings, keyword, page), _closing.Token);
                    if (!result.Ok)
                    {
                        problems.Add($"\"{keyword}\" page {page}: {result.Describe()}");
                        break;
                    }
                    var stamps = TopicSuggester.FromCatalogPage(result.Html, result.FinalUri, _settings);
                    var added = 0;
                    foreach (var stamp in stamps)
                    {
                        if (found.TryGetValue(stamp.Number, out var existing))
                        {
                            var words = (string)existing.Cells[keywordColumn.Index].Value;
                            if (!words.Split(", ").Contains(keyword, StringComparer.OrdinalIgnoreCase))
                                existing.Cells[keywordColumn.Index].Value = words + ", " + keyword;
                            continue;
                        }
                        found[stamp.Number] = AddRow(stamp, keyword);
                        added++;
                    }
                    // A page that brings nothing new means the catalogue has run out (or repeats its last page).
                    if (added == 0) break;
                }
            }
            if (ebayTopic.Length > 0)
            {
                statusLabel.Text = $"Reading eBay listings filed under \"{ebayTopic}\"...";
                var listings = await _ebay.SearchAsync("", _settings.EbayDefaultMarketplaceId, _settings.EbayTopicCategoryId,
                    _settings.EbayTopicMaxPages, _settings.EbayTopicAspectName, ebayTopic, _closing.Token);
                if (!listings.Ok) problems.Add("eBay: " + listings.Error);
                foreach (var stamp in TopicSuggester.FromListingTitles(listings.Items, _settings, _settings.EbayTopicMinSellers))
                {
                    var source = $"eBay \"{ebayTopic}\" ({stamp.Sellers} sellers)";
                    if (found.TryGetValue(stamp.Number, out var existing))
                        existing.Cells[keywordColumn.Index].Value = (string)existing.Cells[keywordColumn.Index].Value + "; " + source;
                    else
                        found[stamp.Number] = AddRow(stamp, source);
                }
            }
            statusLabel.Text = found.Count == 0
                ? "No stamps were found. Try other words (singular often works better) or another eBay topic."
                : $"{found.Count} suggested stamp(s). Tick the ones you want and click Add."
                  + (problems.Count > 0 ? "  Some pages could not be read: " + string.Join("; ", problems) : "");
            if (found.Count == 0 && problems.Count > 0) statusLabel.Text = "The catalogue could not be read: " + string.Join("; ", problems);
        }
        catch (OperationCanceledException)
        {
            // The window is closing.
        }
        finally
        {
            SetBusy(false);
        }
    }

    private DataGridViewRow AddRow(SuggestedStamp stamp, string keyword)
    {
        var wanted = _isWanted(stamp.Number);
        var index = grid.Rows.Add(false, stamp.Number, stamp.Description, keyword, wanted ? AlreadyWanted : "");
        var row = grid.Rows[index];
        row.Tag = stamp;
        if (wanted) MarkWanted(row);
        return row;
    }

    private static void MarkWanted(DataGridViewRow row)
    {
        row.Cells[0].Value = false;
        row.Cells[0].ReadOnly = true;
        row.Cells[4].Value = AlreadyWanted;
        row.DefaultCellStyle.ForeColor = Theme.MutedText;
    }

    private IEnumerable<DataGridViewRow> TickedRows() =>
        grid.Rows.Cast<DataGridViewRow>().Where(r => r.Cells[tickColumn.Index].Value is true && !r.Cells[tickColumn.Index].ReadOnly);

    private void tickAllButton_Click(object sender, EventArgs e)
    {
        var open = grid.Rows.Cast<DataGridViewRow>().Where(r => !r.Cells[tickColumn.Index].ReadOnly).ToList();
        var tick = open.Any(r => r.Cells[tickColumn.Index].Value is not true);
        foreach (var row in open) row.Cells[tickColumn.Index].Value = tick;
        UpdateButtons();
    }

    private void addButton_Click(object sender, EventArgs e)
    {
        var rows = TickedRows().ToList();
        if (rows.Count == 0) return;
        var stamps = rows.Select(r => (SuggestedStamp)r.Tag!).Select(s => new WantedStamp
        {
            Country = _settings.TopicSuggestionCountry,
            Number = s.Number,
            Notes = s.Description.Length > NotesMaxLength ? s.Description[..NotesMaxLength] : s.Description,
        }).ToList();
        if (!_add(stamps)) return;
        foreach (var row in rows) MarkWanted(row);
        statusLabel.Text = $"{stamps.Count} stamp(s) added to the wanted list, ticked for searching.";
        UpdateButtons();
    }

    // A checkbox click only becomes a value change when the cell is committed; commit at once.
    private void grid_CurrentCellDirtyStateChanged(object sender, EventArgs e)
    {
        if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
    }

    private void grid_CellValueChanged(object sender, DataGridViewCellEventArgs e) => UpdateButtons();

    private void grid_CellContentClick(object sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != numberColumn.Index || grid.Rows[e.RowIndex].Tag is not SuggestedStamp stamp) return;
        if (!SearchUrlBuilder.IsHttpUrl(stamp.PageUrl, out var uri)) return;
        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            statusLabel.Text = "The catalogue page could not be opened: " + ex.Message;
        }
    }

    private void SetBusy(bool busy, string message = "")
    {
        _busy = busy;
        if (message.Length > 0) statusLabel.Text = message;
        topicBox.Enabled = keywordsBox.Enabled = refreshTopicsLink.Enabled = !busy;
        ebayTopicBox.Enabled = !busy && _ebay.HasCredentials;
        UseWaitCursor = busy;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        findButton.Enabled = !_busy && (TopicSuggester.SplitKeywords(keywordsBox.Text).Count > 0 || EbayTopic.Length > 0);
        tickAllButton.Enabled = !_busy && grid.Rows.Count > 0;
        addButton.Enabled = !_busy && TickedRows().Any();
    }

    private void ebayTopicBox_SelectedIndexChanged(object sender, EventArgs e) => UpdateButtons();

    private void closeButton_Click(object sender, EventArgs e) => Close();

    private void TopicForm_FormClosed(object sender, FormClosedEventArgs e)
    {
        _closing.Cancel();
        _closing.Dispose();
    }
}
