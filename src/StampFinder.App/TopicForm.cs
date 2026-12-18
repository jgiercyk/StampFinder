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
    private readonly Func<string, string, bool> _isWanted;
    private readonly Func<IReadOnlyList<WantedStamp>, bool> _add;
    private readonly Func<string, IReadOnlyList<WantedStamp>, string> _addToList;
    private string _suggestedListName = "";
    private readonly CancellationTokenSource _closing = new();
    private bool _busy;

    public TopicForm(AppSettings settings, DataStore store, Func<Uri, CancellationToken, Task<FetchResult>> fetch, EbayClient ebay,
        Func<string, string, bool> isWanted, Func<IReadOnlyList<WantedStamp>, bool> add, Func<string, IReadOnlyList<WantedStamp>, string> addToList)
    {
        _addToList = addToList;
        InitializeComponent();
        TickRange.Attach(grid, tickColumn, (rows, tick) =>
        {
            grid.CancelEdit();
            foreach (var row in rows) row.Cells[tickColumn.Index].Value = tick;
            UpdateButtons();
        });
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
        Theme.StyleSecondary(addToListButton);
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
            ebayHintLabel.Text = $"eBay files US stamps under {names.Length} topics (nearest picked). Stamps of every country come from an eBay search for the search words.";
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
                        if (found.TryGetValue(KeyOf(stamp), out var existing))
                        {
                            var words = (string)existing.Cells[keywordColumn.Index].Value;
                            if (!words.Split(", ").Contains(keyword, StringComparer.OrdinalIgnoreCase))
                                existing.Cells[keywordColumn.Index].Value = words + ", " + keyword;
                            continue;
                        }
                        found[KeyOf(stamp)] = AddRow(stamp, keyword);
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
                    Merge(stamp, source);
                }
            }
            // The search words themselves, across every country's stamps on eBay.
            if (_ebay.HasCredentials)
            {
                foreach (var keyword in keywords)
                {
                    // One request per part of the world; the same listing can come back from two of them.
                    var listings = new Dictionary<string, FoundItem>();
                    var failed = false;
                    for (var part = 0; part < _settings.EbayKeywordCategoryIds.Count && !failed; part++)
                    {
                        statusLabel.Text = $"Searching eBay's stamps of every country for \"{keyword}\" ({part + 1} of {_settings.EbayKeywordCategoryIds.Count})...";
                        var answer = await _ebay.SearchAsync(keyword, _settings.EbayDefaultMarketplaceId, _settings.EbayKeywordCategoryIds[part],
                            _settings.EbayKeywordMaxPages, _closing.Token);
                        if (!answer.Ok)
                        {
                            problems.Add($"eBay \"{keyword}\": {answer.Error}");
                            failed = true;
                        }
                        foreach (var item in answer.Items) listings.TryAdd(item.ItemKey, item);
                    }
                    foreach (var stamp in TopicSuggester.FromListingTitles(listings.Values, _settings, _settings.EbayKeywordMinSellers, worldwide: true))
                        Merge(stamp, $"eBay search \"{keyword}\"");
                    if (failed) break;
                }
            }
            void Merge(SuggestedStamp stamp, string source)
            {
                if (found.TryGetValue(KeyOf(stamp), out var existing))
                    existing.Cells[keywordColumn.Index].Value = (string)existing.Cells[keywordColumn.Index].Value + "; " + source;
                else
                    found[KeyOf(stamp)] = AddRow(stamp, source);
            }
            SuggestListName(keywords);
            ApplyFind();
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
        var wanted = _isWanted(CountryOf(stamp), stamp.Number);
        var index = grid.Rows.Add(false, CountryOf(stamp), stamp.Number, stamp.Description, keyword, wanted ? AlreadyWanted : "");
        var row = grid.Rows[index];
        row.Tag = stamp;
        if (wanted) MarkWanted(row);
        return row;
    }

    /// <summary>A catalogue suggestion carries no country: the catalogue lists the suggestion country's stamps.</summary>
    private string CountryOf(SuggestedStamp stamp) => stamp.Country.Length > 0 ? stamp.Country : _settings.TopicSuggestionCountry;

    private string KeyOf(SuggestedStamp stamp) => new WantedStamp { Country = CountryOf(stamp), Number = stamp.Number }.Key;

    private WantedStamp ToWanted(SuggestedStamp stamp) => new()
    {
        Country = CountryOf(stamp),
        Number = stamp.Number,
        Notes = stamp.Description.Length > NotesMaxLength ? stamp.Description[..NotesMaxLength] : stamp.Description,
    };

    /// <summary>Marks a row as on the custom list. It can still be ticked, for a list of its own.</summary>
    private void MarkWanted(DataGridViewRow row)
    {
        row.Cells[statusColumn.Index].Value = AlreadyWanted;
        row.DefaultCellStyle.ForeColor = Theme.MutedText;
    }

    private IEnumerable<DataGridViewRow> TickedRows() =>
        grid.Rows.Cast<DataGridViewRow>().Where(r => r.Cells[tickColumn.Index].Value is true);

    /// <summary>Offers the first search word as the name for a list of its own, unless the user has typed one.</summary>
    private void SuggestListName(IReadOnlyList<string> keywords)
    {
        if (keywords.Count == 0 || (listNameBox.Text.Length > 0 && listNameBox.Text != _suggestedListName)) return;
        var word = keywords[0];
        _suggestedListName = char.ToUpper(word[0], System.Globalization.CultureInfo.CurrentCulture) + word[1..];
        listNameBox.Text = _suggestedListName;
    }

    private void listNameBox_TextChanged(object sender, EventArgs e) => UpdateButtons();

    /// <summary>Puts the ticked stamps on a list of their own (new, or one made here before) without touching the custom list.</summary>
    private void addToListButton_Click(object sender, EventArgs e)
    {
        var rows = TickedRows().ToList();
        var name = listNameBox.Text.Trim();
        if (rows.Count == 0 || name.Length == 0) return;
        statusLabel.Text = _addToList(name, rows.Select(r => ToWanted((SuggestedStamp)r.Tag!)).ToList());
    }

    private void findBox_TextChanged(object sender, EventArgs e) => ApplyFind();

    /// <summary>Hides the rows that do not contain the words in the Find box. Ticks are untouched, hidden or not.</summary>
    private void ApplyFind()
    {
        var words = TextFilter.Words(findBox.Text);
        grid.CurrentCell = null;   // the current row cannot be hidden
        foreach (DataGridViewRow row in grid.Rows)
            row.Visible = TextFilter.Matches(words, row.Cells.Cast<DataGridViewCell>().Where(c => c.OwningColumn != tickColumn).Select(c => Convert.ToString(c.Value)).ToArray());
        UpdateButtons();
    }

    private void tickAllButton_Click(object sender, EventArgs e)
    {
        var open = grid.Rows.Cast<DataGridViewRow>().Where(r => r.Visible).ToList();
        var tick = open.Any(r => r.Cells[tickColumn.Index].Value is not true);
        foreach (var row in open) row.Cells[tickColumn.Index].Value = tick;
        UpdateButtons();
    }

    private void addButton_Click(object sender, EventArgs e)
    {
        var rows = TickedRows().Where(r => (string)r.Cells[statusColumn.Index].Value != AlreadyWanted).ToList();
        if (rows.Count == 0)
        {
            statusLabel.Text = "The ticked stamps are already on your custom list.";
            return;
        }
        var stamps = rows.Select(r => ToWanted((SuggestedStamp)r.Tag!)).ToList();
        if (!_add(stamps)) return;
        foreach (var row in rows) MarkWanted(row);
        statusLabel.Text = $"{stamps.Count} stamp(s) added to the custom list, ticked for searching.";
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
        tickAllButton.Enabled = !_busy && grid.Rows.Cast<DataGridViewRow>().Any(r => r.Visible);
        addButton.Enabled = !_busy && TickedRows().Any();
        addToListButton.Enabled = addButton.Enabled && listNameBox.Text.Trim().Length > 0;
    }

    private void ebayTopicBox_SelectedIndexChanged(object sender, EventArgs e) => UpdateButtons();

    private void closeButton_Click(object sender, EventArgs e) => Close();

    private void TopicForm_FormClosed(object sender, FormClosedEventArgs e)
    {
        _closing.Cancel();
        _closing.Dispose();
    }
}
