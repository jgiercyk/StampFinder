using System.Diagnostics;
using StampFinder.Core;

namespace StampFinder.App;

/// <summary>
/// Main window. Everything here runs on the UI thread; the only background work is the
/// network I/O awaited inside <see cref="SearchRunner"/> and <see cref="SiteForm"/>.
/// </summary>
public partial class MainForm : Form
{
    private const string TimeFormat = "yyyy-MM-dd HH:mm";
    private const string NewMarker = "NEW";
    private const int LogTrimSlack = 50;
    private const string AllStampsChoice = "All stamps";
    private const string DateFormat = "yyyy-MM-dd";
    private static readonly (ListedWithin Value, string Label)[] ListedChoices =
    {
        (ListedWithin.All, "Any time"), (ListedWithin.Today, "Today"), (ListedWithin.ThisWeek, "This week"),
        (ListedWithin.ThisMonth, "This month"), (ListedWithin.Custom, "Custom dates..."),
    };
    private static readonly Padding FilterBoxMargin = new(3, 5, 10, 1);   // room between one tick box and the next
    private const string OpenListingText = "Open listing";
    private const string CustomListName = "Custom list";
    private const string CustomListHint = "Tick the stamps to search for. Select one to edit it below.";
    private const string ChecklistHint = "A checklist: tick the stamps to search for.";
    private const string AllCountriesName = "All countries";
    private const string ExportDateFormat = "yyyy-MM-dd";
    private const string ExportNewHeading = "New";
    private const string ExportLinkHeading = "Link";
    private const string ExportListingsHeading = "Listings for stamp";
    private const string ExportPictureHeading = "Picture";
    private const string SuggestedListSource = "Topic suggestions";
    private const string NoneFoundTip = "Not available: every enabled website was searched for this stamp and none has it listed.";
    private const string ListedTip = "Listings the last searches found for this stamp, counting lots that also hold other stamps on your list.";
    private const string ListedSoFarTip = "Listings found so far. Not every enabled website has answered a search for this stamp yet.";
    private const string NotSearchedTip = "Not known yet: not every enabled website has answered a search for this stamp.";
    private const string OnCustomListTip = "Already on your custom list";
    private const int HeaderBoxGap = 6;                   // space either side of the tick box in the Search heading
    private const int CountryColumnWidth = 62;            // room for a short code such as US
    private const int ChecklistCountryColumnWidth = 104;  // checklists spell country names out
    private static readonly (StampCondition Value, string Label, string Hint)[] ConditionChoices =
    {
        (StampCondition.New, "New", "Mint or unused"), (StampCondition.Used, "Used", ""),
        (StampCondition.Unspecified, "Unspecified", "Neither the title nor the website says"),
    };
    private static readonly (ListingType Value, string Label, string Hint)[] TypeChoices =
    {
        (ListingType.Individual, "Individual", "A single stamp (assumed when nothing says otherwise)"),
        (ListingType.PlateBlock, "Plate block", "Plate blocks and other multiples of the one stamp"),
        (ListingType.Sheet, "Sheet", ""),
        (ListingType.Collection, "Collection", "Several different stamps; lots and accumulations are shown in red"),
        (ListingType.Quantity, "Quantity", "Several copies of the one stamp sold together (\"100 used\", \"lot of 50\"); see the Qty and Each columns"),
        (ListingType.YearSet, "Year set", ""), (ListingType.FirstDayCover, "First day cover", "First day covers and event covers"),
        (ListingType.Other, "Other", "Other or unspecified kinds of item"),
    };

    private readonly DataStore _store;
    private readonly HttpPageFetcher _fetcher;
    private readonly BrowserFetcher _browser;
    private readonly CredentialStore _credentials;
    private readonly EbayClient _ebay;
    private readonly HipStampClient _hipStamp;
    private readonly SiteAccess _access;
    private readonly FileLog _fileLog;
    private readonly Color _newColor;
    private readonly Color _groupColor;
    private readonly ListingClassifier _classifier;
    private readonly ViewState _view;
    private readonly Font _newFont;
    private AppConfig _config;
    private ResultsFile _results;
    private const string SkipFreshLabel = "Skip stamps searched in the last {0} hours";
    private CancellationTokenSource? _searchCancel;
    private bool _closeAfterSearch;
    private Action? _saveSearchProgress;   // set while a search runs
    private readonly System.Diagnostics.Stopwatch _sinceProgressSave = new();
    private bool _refreshingSites;
    private bool _refreshingWanted;
    private bool _refreshingLists;
    private bool _refreshingFilter;
    private bool _applyingSort;
    private bool _applyingWantedSort;
    private string _countryFilter = "";   // country shown in the wanted list; empty = all
    private StampPictureForm? _pictureForm;
    private int _pictureRequest;

    public MainForm(DataStore store, AppConfig config, ResultsFile results)
    {
        InitializeComponent();
        TickRange.Attach(wantedGrid, wantedIncludeColumn, SetTicks);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        _store = store;
        _config = config;
        _results = results;
        _fetcher = new HttpPageFetcher(config.Settings);
        _browser = new BrowserFetcher(config.Settings, store.BrowserDataPath);
        _credentials = new CredentialStore(store);
        _ebay = new EbayClient(config.Settings, _credentials);
        _hipStamp = new HipStampClient(config.Settings, _credentials);
        _access = new SiteAccess(_fetcher, _browser, _ebay, _hipStamp);
        _fileLog = new FileLog(store.LogPath, config.Settings.MaxLogFileBytes);
        _newColor = ColorTranslator.FromHtml(config.Settings.NewResultColor);
        _groupColor = ColorTranslator.FromHtml(config.Settings.GroupResultColor);
        _classifier = new ListingClassifier(config.Settings);
        _view = store.LoadView();
        ApplyTheme();
        foreach (var (value, label, hint) in ConditionChoices) AddFilterBox(conditionFlow, label, value, _view.Conditions.Contains(value), hint);
        foreach (var (value, label, hint) in TypeChoices) AddFilterBox(typeFlow, label, value, _view.Types.Contains(value), hint);
        _refreshingFilter = true;
        listedBox.Items.AddRange(ListedChoices.Select(c => (object)c.Label).ToArray());
        listedBox.SelectedIndex = Math.Max(0, Array.FindIndex(ListedChoices, c => c.Value == _view.Listed));
        listedFromPicker.Value = InPickerRange(_view.CustomFrom ?? DateTime.Today);
        listedToPicker.Value = InPickerRange(_view.CustomTo ?? DateTime.Today);
        ShowCustomDates();
        _refreshingFilter = false;
        _newFont = new Font(resultsGrid.Font, FontStyle.Bold);
        skipFreshBox.Text = string.Format(SkipFreshLabel, config.Settings.SearchFreshHours);
        skipFreshBox.Checked = _view.SkipFreshSearches;
        skipFreshBox.CheckedChanged += skipFreshBox_CheckedChanged;

        countryBox.Text = config.Settings.DefaultCountry;
        RefreshWanted();
        RefreshSites();
        RefreshResults();
        SetSearching(false);
        Log($"Data folder: {store.Home}");
        if (_credentials.LoadProblem is { } problem) Log(problem);
        if (_credentials.HipStampLoadProblem is { } hipStampProblem) Log(hipStampProblem);
    }

    private void ApplyTheme()
    {
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        commandBar.BackColor = rightSplit.Panel1.BackColor = rightSplit.Panel2.BackColor = Theme.Surface;
        filterPanel.BackColor = resultsHeader.BackColor = Theme.Surface;
        commandBarLine.BackColor = Theme.Border;
        Theme.StylePrimary(searchButton, Theme.SearchGlyph);
        Theme.StyleSecondary(cancelButton, Theme.CancelGlyph);
        Theme.StyleSecondary(clearResultsButton, Theme.ClearGlyph);
        Theme.StyleSecondary(topicButton, Theme.TopicGlyph);
        Theme.StyleSecondary(exportButton, Theme.ExportGlyph);
        foreach (var button in new[] { addWantedButton, updateWantedButton, removeWantedButton, addSiteButton, editSiteButton, removeSiteButton })
            Theme.StyleSecondary(button);
        Theme.StyleGrid(resultsGrid);
        Theme.StyleGrid(wantedGrid);
        resultsTitleLabel.Font = Theme.TitleFont;
        logHeaderLabel.Font = Theme.StrongFont;
        resultsCountLabel.ForeColor = wantedHintLabel.ForeColor = sitesHintLabel.ForeColor = Theme.MutedText;
        resetFiltersLink.LinkColor = urlColumn.LinkColor = wantedNumberColumn.LinkColor = Theme.Accent;
        importListLink.LinkColor = removeListLink.LinkColor = Theme.Accent;
        checklistHintLabel.ForeColor = Theme.MutedText;
        Theme.StyleSecondary(copyToCustomButton);
        newColumn.DefaultCellStyle.ForeColor = Theme.Accent;
    }

    // ---- wanted stamps -------------------------------------------------------------

    private void addWantedButton_Click(object sender, EventArgs e)
    {
        if (!_config.ActiveIsEditable) return;   // a checklist is not typed into
        if (ReadWantedBoxes(replacing: null) is not { } stamp) return;
        if (!ChangeConfig(c => c.ActiveWanted.Add(stamp))) return;
        numberBox.Clear();
        notesBox.Clear();
        numberBox.Focus();
        Log($"Added wanted stamp {stamp.Key}.");
    }

    private void updateWantedButton_Click(object sender, EventArgs e)
    {
        if (!_config.ActiveIsEditable) return;
        if (SelectedWanted() is not { } original)
        {
            ShowProblem("Select one stamp in the list first, change it in the boxes below, then click Save Changes.");
            return;
        }
        if (ReadWantedBoxes(replacing: original) is not { } edited) return;

        var oldKey = original.Key;
        var changed = ChangeConfig(_ =>
        {
            if (original.Key != edited.Key) (original.PictureTitle, original.PictureImageUrl, original.PicturePageUrl) = ("", "", "");
            original.Country = edited.Country;
            original.Number = edited.Number;
            original.Notes = edited.Notes;
        });
        if (!changed) return;
        SelectWanted(edited.Key);
        Log(oldKey == edited.Key
            ? $"Updated wanted stamp {oldKey}."
            : $"Changed wanted stamp {oldKey} to {edited.Key}; saved listings for {oldKey} were dropped.");
    }

    /// <summary>The stamp typed into the boxes, or null (after telling the user why) when it is not acceptable.</summary>
    private WantedStamp? ReadWantedBoxes(WantedStamp? replacing)
    {
        var stamp = new WantedStamp
        {
            Country = countryBox.Text.Trim(),
            Number = numberBox.Text.Trim(),
            Notes = notesBox.Text.Trim(),
        };
        var errors = ConfigValidator.ValidateWanted(stamp);
        if (_config.ActiveWanted.Any(w => w != replacing && w.Key == stamp.Key)) errors.Add($"{stamp.Key} is already on the list.");
        if (errors.Count == 0) return stamp;
        ShowProblem(string.Join("\n", errors));
        return null;
    }

    private WantedStamp? SelectedWanted() =>
        wantedGrid.SelectedRows.Count == 1 ? wantedGrid.SelectedRows[0].Tag as WantedStamp : null;

    private void SelectWanted(string key)
    {
        foreach (DataGridViewRow row in wantedGrid.Rows)
            row.Selected = row.Tag is WantedStamp stamp && stamp.Key == key;
    }

    private void wantedGrid_SelectionChanged(object sender, EventArgs e)
    {
        if (_refreshingWanted || SelectedWanted() is not { } stamp) return;
        countryBox.Text = stamp.Country;
        numberBox.Text = stamp.Number;
        notesBox.Text = stamp.Notes;
    }

    // A checkbox click only becomes a value change when the cell is committed; commit at once.
    private void wantedGrid_CurrentCellDirtyStateChanged(object sender, EventArgs e)
    {
        if (wantedGrid.IsCurrentCellDirty && wantedGrid.CurrentCell is DataGridViewCheckBoxCell)
            wantedGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
    }

    private void wantedGrid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
    {
        if (_refreshingWanted || e.RowIndex < 0 || e.ColumnIndex != wantedIncludeColumn.Index) return;
        if (wantedGrid.Rows[e.RowIndex].Tag is not WantedStamp stamp) return;
        var include = wantedGrid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value is true;
        if (include == stamp.Include) return;

        stamp.Include = include;
        try
        {
            _store.SaveConfig(_config);
            Log($"{stamp.Key} {(include ? "included in" : "excluded from")} searches.");
            wantedGrid.InvalidateColumn(wantedIncludeColumn.Index);
            ShowTickCount();
            RefreshResults();   // only ticked stamps are listed and offered in "Show stamp"
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            stamp.Include = !include;
            ShowProblem(ex.Message);
            RefreshWanted();
        }
    }

    /// <summary>
    /// Ticks or unticks the given rows and saves once. The rows stay where they are, highlighted,
    /// so the next range can be picked without finding the place again.
    /// </summary>
    private void SetTicks(IReadOnlyList<DataGridViewRow> rows, bool include)
    {
        var changing = rows.Where(r => r.Tag is WantedStamp stamp && stamp.Include != include).ToList();
        if (changing.Count == 0) return;
        var stamps = changing.Select(r => (WantedStamp)r.Tag!).ToList();
        stamps.ForEach(s => s.Include = include);
        try
        {
            _store.SaveConfig(_config);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            stamps.ForEach(s => s.Include = !include);
            ShowProblem(ex.Message);
            RefreshWanted();
            return;
        }
        _refreshingWanted = true;   // the cells follow the saved ticks; nothing more to save per cell
        try
        {
            wantedGrid.CancelEdit();
            foreach (var row in changing) row.Cells[wantedIncludeColumn.Index].Value = include;
        }
        finally
        {
            _refreshingWanted = false;
        }
        Log(stamps.Count == 1
            ? $"{stamps[0].Key} {(include ? "included in" : "excluded from")} searches."
            : $"{stamps.Count} highlighted stamp(s) {(include ? "ticked for" : "unticked from")} searching: {string.Join(", ", stamps.Select(s => s.Key))}.");
        wantedGrid.InvalidateColumn(wantedIncludeColumn.Index);
        ShowTickCount();
        RefreshResults();   // only ticked stamps are listed and offered in "Show stamp"
    }

    private async void wantedGrid_CellContentClick(object sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != wantedNumberColumn.Index) return;
        if (wantedGrid.Rows[e.RowIndex].Tag is not WantedStamp stamp) return;
        var request = ++_pictureRequest;
        try
        {
            var settings = _config.Settings;
            if (_pictureForm is null || _pictureForm.IsDisposed)
            {
                _pictureForm = new StampPictureForm();
                _pictureForm.Show(this);
            }
            var form = _pictureForm;
            form.Activate();

            var tried = new List<string>();
            if (CatalogPictureFinder.Covers(settings, stamp))
            {
                tried.Add(settings.CatalogPictureSiteName);
                form.ShowLooking(stamp.Key, settings.CatalogPictureSiteName);
                var (picture, problem) = await FindCatalogPictureAsync(stamp);
                if (request != _pictureRequest || form.IsDisposed) return;   // another stamp was clicked, or the window was closed
                if (picture is not null)
                {
                    var browserEnvironment = await _browser.EnvironmentAsync();
                    if (request != _pictureRequest || form.IsDisposed) return;
                    await form.ShowPictureAsync(stamp.Key, picture, settings.CatalogPictureSiteName, browserEnvironment);
                    return;
                }
                Log($"Picture of {stamp.Key}: {problem}");
            }

            // No catalogue picture: a seller's photo from a listing on one of the ticked websites, in their order.
            foreach (var site in _config.Sites.Where(s => s.Enabled && s.IsSearchable).ToList())
            {
                tried.Add(site.Name);
                form.ShowLooking(stamp.Key, site.Name);
                var (photo, problem) = await FindListingPictureAsync(site, stamp);
                if (request != _pictureRequest || form.IsDisposed) return;
                if (photo is not null)
                {
                    var browserEnvironment = await _browser.EnvironmentAsync();
                    if (request != _pictureRequest || form.IsDisposed) return;
                    await form.ShowPictureAsync(stamp.Key, photo, site.Name, browserEnvironment, sellerPhoto: true);
                    return;
                }
                Log($"Picture of {stamp.Key}: {problem}");
            }
            var reason = $"No picture of {stamp.Key} was found on {string.Join(", ", tried)}.";

            var address = SearchUrlBuilder.Build(settings.StampPictureUrlTemplate, settings.StampPictureQueryFormat, stamp);
            var words = SearchUrlBuilder.BuildQuery(settings.StampPictureQueryFormat, stamp);
            var environment = await _browser.EnvironmentAsync();
            if (request != _pictureRequest || form.IsDisposed) return;
            await form.ShowImageSearchAsync(stamp.Key, reason, words, address, environment);
        }
        catch (Exception ex)
        {
            // Boundary catch: WebView2 start-up can fail in several ways (runtime missing, profile locked).
            ShowProblem("The picture window could not open: " + ex.Message);
        }
    }

    /// <summary>
    /// The stamp's catalogue picture: the one remembered from an earlier look-up, otherwise a fresh
    /// search of the catalogue through the built-in browser (its results are drawn by script).
    /// </summary>
    private async Task<(StampPicture? Picture, string Problem)> FindCatalogPictureAsync(WantedStamp stamp)
    {
        var settings = _config.Settings;
        var site = settings.CatalogPictureSiteName;

        if (SearchUrlBuilder.IsHttpUrl(stamp.PictureImageUrl, out var remembered))
        {
            // Downloading it proves the remembered address still serves a picture before it is shown.
            var (bytes, _) = await _fetcher.GetBytesAsync(remembered, CancellationToken.None);
            if (bytes is not null) return (new StampPicture(stamp.PictureTitle, stamp.PictureImageUrl, stamp.PicturePageUrl), "");
            // The remembered address no longer works (the dealer re-shot the stamp): look it up again.
        }

        var searchUri = SearchUrlBuilder.Build(settings.CatalogPictureSearchUrlTemplate, settings.CatalogPictureQueryFormat, stamp);
        var page = await _browser.GetAsync(searchUri, CancellationToken.None);
        if (!page.Ok) return (null, $"{site} could not be read ({page.Describe()}).");

        var found = CatalogPictureFinder.Find(page.Html, page.FinalUri, stamp.Number, settings);
        if (found is null) return (null, $"{site} has no picture captioned exactly \"{stamp.Number}\".");

        var (image, error) = await _fetcher.GetBytesAsync(new Uri(found.ImageUrl), CancellationToken.None);
        if (image is null) return (null, $"The picture on {site} could not be downloaded ({error}).");

        RememberPicture(stamp, found);
        return (found, "");
    }

    /// <summary>
    /// A seller's photo of the stamp from one website's current listings. Nothing is remembered:
    /// the listing, and its photo, can be gone tomorrow.
    /// </summary>
    private async Task<(StampPicture? Picture, string Problem)> FindListingPictureAsync(SiteConfig site, WantedStamp stamp)
    {
        var settings = _config.Settings;
        var outcome = await new SearchRunner(_access, settings).SearchPairAsync(site, stamp, CancellationToken.None);
        if (!outcome.Success) return (null, $"{site.Name} could not be searched ({outcome.Error}).");

        var candidates = ListingPictureFinder.Candidates(outcome.Items, stamp, new ListingClassifier(settings));
        foreach (var candidate in candidates.Take(settings.ListingPictureCandidates))
        {
            var (bytes, _) = await _fetcher.GetBytesAsync(new Uri(candidate.ImageUrl), CancellationToken.None);
            if (bytes is not null) return (candidate, "");
        }
        return (null, candidates.Count == 0
            ? $"{site.Name} has no listing with a photo that names {stamp.Number}."
            : $"the listing photos on {site.Name} could not be downloaded.");
    }

    private void RememberPicture(WantedStamp stamp, StampPicture found)
    {
        if (!_config.Wanted.Contains(stamp) && !_config.Checklists.Any(l => l.Stamps.Contains(stamp))) return;   // removed while the look-up ran
        var before = (stamp.PictureTitle, stamp.PictureImageUrl, stamp.PicturePageUrl);
        (stamp.PictureTitle, stamp.PictureImageUrl, stamp.PicturePageUrl) = (found.Title, found.ImageUrl, found.PageUrl);
        try
        {
            _store.SaveConfig(_config);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            // Not remembering only costs a repeat look-up next time; the picture is still shown.
            (stamp.PictureTitle, stamp.PictureImageUrl, stamp.PicturePageUrl) = before;
            Log($"Could not remember the picture of {stamp.Key}: {ex.Message}");
        }
    }

    private void numberBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter) return;
        e.SuppressKeyPress = true;
        addWantedButton_Click(sender, e);
    }

    /// <summary>Opens the topic window; the stamps the user ticks there join the wanted list like ones typed in.</summary>
    private void topicItem_Click(object sender, EventArgs e)
    {
        if (_searchCancel is not null) return;
        using var dialog = new TopicForm(_config.Settings, _store, _browser.GetAsync, _ebay,
            (country, number) => _config.Wanted.Any(w => w.Key == new WantedStamp { Country = country, Number = number }.Key),
            AddSuggested, AddSuggestedToList);
        dialog.ShowDialog(this);
    }

    private bool AddSuggested(IReadOnlyList<WantedStamp> stamps)
    {
        var keys = _config.Wanted.Select(w => w.Key).ToHashSet();
        var fresh = stamps.Where(s => ConfigValidator.ValidateWanted(s).Count == 0 && keys.Add(s.Key)).ToList();
        if (fresh.Count == 0 || !ChangeConfig(c => c.Wanted.AddRange(fresh))) return false;
        Log($"Added {fresh.Count} suggested stamp(s): {string.Join(", ", fresh.Select(s => s.Key))}.");
        return true;
    }

    /// <summary>
    /// Puts suggested stamps on a list of their own: a new one, or one made this way before.
    /// The list in use does not change. Returns the line to show the user.
    /// </summary>
    private string AddSuggestedToList(string name, IReadOnlyList<WantedStamp> stamps)
    {
        if (string.Equals(name, CustomListName, StringComparison.OrdinalIgnoreCase))
            return $"\"{CustomListName}\" is your main list; use Add Ticked to Custom List for it, or type another name.";
        var existing = _config.Checklists.FirstOrDefault(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing is { Editable: false }) return $"\"{existing.Name}\" is an imported checklist and is not added to. Type another name.";

        var keys = (existing?.Stamps ?? new List<WantedStamp>()).Select(w => w.Key).ToHashSet();
        var fresh = stamps.Where(s => ConfigValidator.ValidateWanted(s).Count == 0 && keys.Add(s.Key)).ToList();
        if (fresh.Count == 0) return $"Those stamps are already on the list \"{name}\".";
        var saved = ChangeLists(c =>
        {
            if (existing is null) c.Checklists.Add(new WantedList { Name = name, Source = SuggestedListSource, Editable = true, Stamps = fresh });
            else existing.Stamps.AddRange(fresh);
        });
        if (!saved) return "The list could not be saved.";
        Log($"{fresh.Count} suggested stamp(s) {(existing is null ? "put on the new list" : "added to the list")} \"{name}\".");
        return $"{fresh.Count} stamp(s) {(existing is null ? "put on the new list" : "added to the list")} \"{name}\", ticked. Choose it in the List box on the Wanted Stamps tab to search for them.";
    }

    private void removeWantedButton_Click(object sender, EventArgs e)
    {
        if (!_config.ActiveIsEditable) return;
        var keys = wantedGrid.SelectedRows.Cast<DataGridViewRow>().Select(r => ((WantedStamp)r.Tag!).Key).ToHashSet();
        if (keys.Count == 0) return;
        if (ChangeConfig(c => c.ActiveWanted.RemoveAll(w => keys.Contains(w.Key))))
            Log($"Removed wanted stamp(s): {string.Join(", ", keys)}.");
    }

    private void RefreshWanted()
    {
        RefreshLists();
        _refreshingWanted = true;
        wantedGrid.Rows.Clear();
        var checklist = _config.ActiveChecklist is not null;
        var onCustom = checklist ? _config.Wanted.Select(w => w.Key).ToHashSet() : new HashSet<string>();
        foreach (var stamp in ShownWanted().OrderBy(w => w.Country).ThenBy(w => w.Number, new NaturalComparer()))
        {
            var index = wantedGrid.Rows.Add(stamp.Include, stamp.Country, stamp.Number, "", stamp.Notes);
            var row = wantedGrid.Rows[index];
            row.Tag = stamp;
            if (!onCustom.Contains(stamp.Key)) continue;
            // Already on the custom list: the whole row is tinted, which costs no column.
            row.DefaultCellStyle.BackColor = Theme.Owned;
            row.DefaultCellStyle.SelectionBackColor = Theme.OwnedSelected;
            row.Cells[wantedCountryColumn.Index].ToolTipText = row.Cells[wantedNumberColumn.Index].ToolTipText = OnCustomListTip;
        }
        ShowAvailability();
        ApplyWantedSort();
        wantedGrid.ClearSelection();
        _refreshingWanted = false;
    }

    /// <summary>
    /// Fills the Listings column from the saved results: a count, the "none anywhere" mark when
    /// every enabled website answered and had none, or nothing while that is not known. A lot
    /// found for several stamps counts for each of them (the results show it once). Returns
    /// true when a cell changed.
    /// </summary>
    private bool ShowAvailability()
    {
        var counts = StampAvailability.Counts(_results.Listings, _classifier.IsExcluded);
        var sites = _config.Sites.Where(s => s.Enabled).Select(s => s.Name).ToList();
        var changed = false;
        foreach (DataGridViewRow row in wantedGrid.Rows)
        {
            if (row.Tag is not WantedStamp stamp) continue;
            var availability = StampAvailability.Of(stamp, counts.GetValueOrDefault(stamp.Key), _results, sites);
            var cell = row.Cells[wantedListingsColumn.Index];
            var text = availability.State switch
            {
                AvailabilityState.Listed => availability.Listings.ToString(),
                AvailabilityState.NoneFound => _config.Settings.NoListingsText,
                _ => "",
            };
            changed |= !Equals(cell.Value, text);
            cell.Value = text;
            cell.Tag = availability;
            cell.Style.Font = availability.State == AvailabilityState.NoneFound ? Theme.StrongFont : null;
            cell.ToolTipText = availability.State switch
            {
                AvailabilityState.NoneFound => NoneFoundTip,
                AvailabilityState.Listed => availability.EverySiteAsked ? ListedTip : ListedSoFarTip,
                _ => stamp.Include ? NotSearchedTip : "",
            };
        }
        return changed;
    }

    /// <summary>Puts the list back in the order the user last chose by clicking a heading (rows are rebuilt on every change).</summary>
    private void ApplyWantedSort()
    {
        foreach (DataGridViewColumn column in wantedGrid.Columns) column.HeaderCell.SortGlyphDirection = SortOrder.None;
        if (wantedGrid.Columns[_view.WantedSortColumn] is not { SortMode: DataGridViewColumnSortMode.Automatic, Visible: true } chosen) return;
        _applyingWantedSort = true;
        wantedGrid.Sort(chosen, _view.WantedSortDescending ? System.ComponentModel.ListSortDirection.Descending : System.ComponentModel.ListSortDirection.Ascending);
        _applyingWantedSort = false;
    }

    /// <summary>Scott numbers sort by value; ties fall back to country then number so the order is always the same.</summary>
    private void wantedGrid_SortCompare(object sender, DataGridViewSortCompareEventArgs e)
    {
        if (wantedGrid.Rows[e.RowIndex1].Tag is not WantedStamp a || wantedGrid.Rows[e.RowIndex2].Tag is not WantedStamp b) return;
        var natural = new NaturalComparer();
        var result =
            e.Column == wantedNumberColumn ? natural.Compare(a.Number, b.Number)
            : e.Column == wantedListingsColumn ? ScarcityOf(e.RowIndex1).CompareTo(ScarcityOf(e.RowIndex2))
            : string.Compare(Convert.ToString(e.CellValue1), Convert.ToString(e.CellValue2), StringComparison.CurrentCultureIgnoreCase);
        if (result == 0) result = string.Compare(a.Country, b.Country, StringComparison.CurrentCultureIgnoreCase);
        e.SortResult = result != 0 ? result : natural.Compare(a.Number, b.Number);
        e.Handled = true;
    }

    private long ScarcityOf(int rowIndex) =>
        wantedGrid.Rows[rowIndex].Cells[wantedListingsColumn.Index].Tag is Availability availability ? StampAvailability.SortKey(availability) : long.MaxValue;

    private void wantedGrid_Sorted(object? sender, EventArgs e)
    {
        if (_applyingWantedSort || wantedGrid.SortedColumn is not { } column) return;
        _view.WantedSortColumn = column.Name;
        _view.WantedSortDescending = wantedGrid.SortOrder == SortOrder.Descending;
        SaveView();
    }

    // ---- tick box in the Search heading --------------------------------------------

    /// <summary>Ticked when every stamp on the list is ticked, empty when none is, filled when some are.</summary>
    private System.Windows.Forms.VisualStyles.CheckBoxState HeaderBoxState()
    {
        var stamps = ShownWanted();
        var ticked = stamps.Count(s => s.Include);
        return ticked == 0 ? System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedNormal
            : ticked == stamps.Count ? System.Windows.Forms.VisualStyles.CheckBoxState.CheckedNormal
            : System.Windows.Forms.VisualStyles.CheckBoxState.MixedNormal;
    }

    private void wantedGrid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex != -1 || e.ColumnIndex != wantedIncludeColumn.Index || e.Graphics is null || e.CellStyle is null) return;
        e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);
        var state = HeaderBoxState();
        var box = CheckBoxRenderer.GetGlyphSize(e.Graphics, state);
        var gap = HeaderBoxGap * DeviceDpi / Theme.StandardDpi;
        var at = new Point(e.CellBounds.Left + gap, e.CellBounds.Top + (e.CellBounds.Height - box.Height) / 2);
        CheckBoxRenderer.DrawCheckBox(e.Graphics, at, state);
        var textArea = Rectangle.FromLTRB(at.X + box.Width + gap, e.CellBounds.Top, e.CellBounds.Right, e.CellBounds.Bottom);
        TextRenderer.DrawText(e.Graphics, wantedIncludeColumn.HeaderText, e.CellStyle.Font, textArea, e.CellStyle.ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        e.Handled = true;
    }

    /// <summary>The heading's box ticks the whole list, or unticks it when everything is already ticked.</summary>
    private void wantedGrid_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || e.ColumnIndex != wantedIncludeColumn.Index) return;
        SetAllTicks(HeaderBoxState() != System.Windows.Forms.VisualStyles.CheckBoxState.CheckedNormal);
    }

    // ---- wanted lists --------------------------------------------------------------

    /// <summary>Shows which list is in use and swaps the editing boxes (custom list) for the copy button (a checklist).</summary>
    private void RefreshLists()
    {
        var active = _config.ActiveChecklist;
        _refreshingLists = true;
        listBox.Items.Clear();
        listBox.Items.Add(CustomListName);
        listBox.Items.AddRange(_config.Checklists.Select(l => (object)l.Name).ToArray());
        listBox.SelectedIndex = active is null ? 0 : _config.Checklists.IndexOf(active) + 1;
        _refreshingLists = false;

        var custom = _config.ActiveIsEditable;   // the custom list or a list of the user's own
        foreach (var control in new Control[] { countryLabel, countryBox, numberLabel, numberBox, notesLabel, notesBox, addWantedButton, updateWantedButton, removeWantedButton })
            control.Visible = custom;
        copyToCustomButton.Visible = checklistHintLabel.Visible = !custom;
        removeListLink.Visible = active is not null;
        updateListLink.Visible = active is { CatalogTopic.Length: > 0 };

        var countries = _config.ActiveWanted.Select(w => w.Country).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c, StringComparer.CurrentCultureIgnoreCase).ToList();
        var chosen = countries.FindIndex(c => string.Equals(c, _countryFilter, StringComparison.OrdinalIgnoreCase));
        if (chosen < 0) _countryFilter = "";   // that country is not on this list
        _refreshingLists = true;
        countryFilterBox.Items.Clear();
        countryFilterBox.Items.Add($"{AllCountriesName} ({countries.Count})");
        countryFilterBox.Items.AddRange(countries.Cast<object>().ToArray());
        countryFilterBox.SelectedIndex = chosen + 1;
        _refreshingLists = false;
        ShowTickCount();
        wantedCountryColumn.Width = (active is null ? CountryColumnWidth : ChecklistCountryColumnWidth) * DeviceDpi / Theme.StandardDpi;
    }

    /// <summary>
    /// Applies a change to the lists and saves it. Unlike <see cref="ChangeConfig"/> it leaves the
    /// saved listings alone: looking at another list must not throw away what the last search found.
    /// </summary>
    private bool ChangeLists(Action<AppConfig> change)
    {
        try
        {
            change(_config);
            _store.SaveConfig(_config);
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            ShowProblem(ex.Message);
            ReloadFromDisk();
            return false;
        }
        finally
        {
            RefreshWanted();
            RefreshResults();
        }
    }

    /// <summary>The stamps of the list in use that the country choice lets through.</summary>
    private List<WantedStamp> ShownWanted()
    {
        var words = TextFilter.Words(wantedFindBox.Text);
        if (_countryFilter.Length == 0 && words.Count == 0) return _config.ActiveWanted;
        return _config.ActiveWanted
            .Where(w => _countryFilter.Length == 0 || string.Equals(w.Country, _countryFilter, StringComparison.OrdinalIgnoreCase))
            .Where(w => TextFilter.Matches(words, w.Country, w.Number, w.Notes))
            .ToList();
    }

    /// <summary>Typing in Find only changes which rows are shown, like the country choice; nothing is saved or searched differently.</summary>
    private void wantedFindBox_TextChanged(object sender, EventArgs e) => RefreshWanted();

    private void resultsFindBox_TextChanged(object sender, EventArgs e)
    {
        if (!_refreshingFilter) RefreshResults();
    }

    /// <summary>The hint above the list, with how many stamps of the whole list are ticked (a country choice can hide some).</summary>
    private void ShowTickCount()
    {
        var all = _config.ActiveWanted;
        // Ticked stamps the country choice or Find box hides are still searched, so they are counted out loud.
        var hidden = all.Count(s => s.Include) - ShownWanted().Count(s => s.Include);
        // The warning takes the hint's place: the line has room for one of them.
        wantedHintLabel.Text = hidden > 0
            ? $"{all.Count(s => s.Include)} of {all.Count} ticked. {hidden} ticked are hidden here but still searched."
            : $"{(_config.ActiveIsEditable ? CustomListHint : ChecklistHint)} {all.Count(s => s.Include)} of {all.Count} ticked.";
    }

    /// <summary>Choosing a country only changes which rows are shown; nothing is saved or searched differently.</summary>
    private void countryFilterBox_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (_refreshingLists || countryFilterBox.SelectedIndex < 0) return;
        _countryFilter = countryFilterBox.SelectedIndex == 0 ? "" : (string)countryFilterBox.SelectedItem;
        RefreshWanted();
    }

    private void listBox_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (_refreshingLists || listBox.SelectedIndex < 0) return;
        var name = listBox.SelectedIndex == 0 ? "" : (string)listBox.SelectedItem;
        if (string.Equals(name, _config.ActiveList, StringComparison.OrdinalIgnoreCase)) return;
        _countryFilter = "";   // a new list starts with every country shown
        _refreshingWanted = true;
        wantedFindBox.Clear();   // and every row
        _refreshingWanted = false;
        if (ChangeLists(c => c.ActiveList = name))
            Log($"List in use: {(name.Length == 0 ? CustomListName : name)}. Run a search to see its listings.");
    }

    private void SetAllTicks(bool include)
    {
        var stamps = ShownWanted();   // like a filtered spreadsheet: only the rows on show
        if (_searchCancel is not null || stamps.All(s => s.Include == include)) return;
        var which = (_countryFilter.Length == 0 ? "on the list" : $"of {_countryFilter}")
            + (wantedFindBox.Text.Trim().Length > 0 ? $" matching \"{wantedFindBox.Text.Trim()}\"" : "");
        if (ChangeLists(_ => stamps.ForEach(s => s.Include = include)))
            Log($"All {stamps.Count} stamp(s) {which} {(include ? "ticked for" : "unticked from")} searching.");
    }

    private void importChecklist_Click(object sender, EventArgs e)
    {
        if (_searchCancel is not null) return;
        using var dialog = new OpenFileDialog { Title = "Import a checklist", Filter = "Excel workbook (*.xlsx)|*.xlsx", CheckFileExists = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        ChecklistImport import;
        try
        {
            import = ChecklistImporter.Read(dialog.FileName, _config.Settings);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            ShowProblem("The checklist was NOT imported.\n\n" + ex.Message);
            return;
        }
        if (import.Stamps.Count == 0)
        {
            ShowProblem("The checklist was NOT imported: it has no rows with a catalogue number.");
            return;
        }

        var existing = _config.Checklists.FirstOrDefault(l => string.Equals(l.Name, import.Name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            var answer = MessageBox.Show(this,
                $"\"{import.Name}\" was imported before.\n\nReplace it with this file? Ticks are kept for stamps that are still on it.",
                Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
            if (answer != DialogResult.OK) return;
        }

        var list = new WantedList { Name = import.Name, Source = Path.GetFileName(dialog.FileName), Stamps = import.Stamps.ToList() };
        var imported = ChangeLists(c =>
        {
            if (existing is null) c.Checklists.Add(list);
            else
            {
                var ticked = existing.Stamps.Where(s => s.Include).Select(s => s.Key).ToHashSet();
                list.Stamps.ForEach(s => s.Include = ticked.Contains(s.Key));
                c.Checklists[c.Checklists.IndexOf(existing)] = list;
            }
            c.ActiveList = list.Name;
        });
        if (!imported) return;
        Log($"Imported \"{list.Name}\": {list.Stamps.Count} stamp(s), none ticked yet." +
            (import.WithoutNumber > 0 ? $" {import.WithoutNumber} row(s) without a usable catalogue number were left out." : "") +
            (import.Repeats > 0 ? $" {import.Repeats} repeated number(s) were listed once." : ""));
    }

    private void catalogTopic_Click(object sender, EventArgs e) => ReadCatalogTopic(null);

    private void updateListLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        if (_config.ActiveChecklist is { CatalogTopic.Length: > 0 } list) ReadCatalogTopic(list);
    }

    /// <summary>
    /// Starts a list of the user's own from a catalogue topic they pick, or (given a list) reads that
    /// list's topic into it again. The list is editable: numbers found on other websites are added
    /// to it by hand or from Suggest by Topic. Nothing changes unless the whole topic was read, and
    /// nothing already on a list is changed or removed.
    /// </summary>
    private void ReadCatalogTopic(WantedList? update)
    {
        if (_searchCancel is not null) return;
        using var dialog = new CatalogTopicForm(_config.Settings, _fetcher, update?.CatalogTopic);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result is not { Ok: true } import) return;

        var topic = CatalogTopics.NameOf(_config.Settings, import.Path);
        if (import.Stamps.Count == 0)
        {
            ShowProblem($"No list was made or changed: none of the {import.Items} catalogue item(s) under \"{topic}\" is a single stamp with a catalogue number.");
            return;
        }
        // A topic picked a second time brings its list up to date instead of making another.
        var existing = update ?? _config.Checklists.FirstOrDefault(l => string.Equals(l.CatalogTopic, import.Path, StringComparison.OrdinalIgnoreCase));
        var name = existing?.Name ?? CatalogTopics.ListName(_config.Settings, topic);
        if (existing is null && NameTaken(name))
            name = CatalogTopics.ListName(_config.Settings, import.Path.Replace(_config.Settings.CatalogTopicSeparator, " " + _config.Settings.CatalogTopicSeparator + " "));
        if (existing is null && NameTaken(name))
        {
            ShowProblem($"No list was made: another list is already called \"{name}\". Remove or rename that one first.");
            return;
        }

        var change = CatalogTopics.Apply(existing is null ? Array.Empty<WantedStamp>() : existing.Stamps, import.Stamps);
        var saved = ChangeLists(c =>
        {
            if (existing is null)
                c.Checklists.Add(new WantedList { Name = name, Source = _config.Settings.CatalogTopicSiteUrl, CatalogTopic = import.Path, Editable = true, Stamps = change.Stamps });
            else existing.Stamps = change.Stamps;
            c.ActiveList = name;
        });
        if (!saved) return;
        var leftOut = import.Skipped > 0 ? $" {import.Skipped} catalogue item(s) that are not single stamps or plain sets were left out." : "";
        Log(existing is null
            ? $"Started the list \"{name}\" from the catalogue: {change.Stamps.Count} stamp(s) from {import.Items} item(s), none ticked yet. Add numbers found elsewhere below, or from Suggest by Topic using this list name.{leftOut}"
            : $"Updated \"{name}\" from the catalogue: {change.Added} stamp(s) added that it did not have; {change.Stamps.Count} stamp(s) now. Nothing was changed or removed.{leftOut}");

        bool NameTaken(string candidate) =>
            string.Equals(candidate, CustomListName, StringComparison.OrdinalIgnoreCase)
            || _config.Checklists.Any(l => string.Equals(l.Name, candidate, StringComparison.OrdinalIgnoreCase));
    }

    private void removeListLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        if (_searchCancel is not null || _config.ActiveChecklist is not { } list) return;
        var answer = MessageBox.Show(this,
            $"Remove the list \"{list.Name}\" from StampFinder?\n\n" + (list.Editable
                ? "It is a list you made here, so its stamps and ticks are gone for good."
                : "Your spreadsheet is not touched; you can import it again."),
            Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
        if (answer != DialogResult.OK) return;
        if (ChangeLists(c => { c.Checklists.Remove(list); c.ActiveList = ""; }))
            Log($"Removed the list \"{list.Name}\".");
    }

    /// <summary>Copies the selected checklist stamps to the custom list; the checklist stays the list in use.</summary>
    private void copyToCustomButton_Click(object sender, EventArgs e)
    {
        if (_searchCancel is not null || _config.ActiveChecklist is null) return;
        var selected = wantedGrid.SelectedRows.Cast<DataGridViewRow>().Select(r => r.Tag).OfType<WantedStamp>().ToList();
        if (selected.Count == 0)
        {
            ShowProblem("Select one or more stamps in the list first (click a row; Ctrl or Shift selects several).");
            return;
        }
        var keys = _config.Wanted.Select(w => w.Key).ToHashSet();
        var fresh = selected.Where(s => keys.Add(s.Key)).Select(s =>
        {
            var copy = s.Clone();
            copy.Include = true;   // as when a stamp is typed into the custom list
            return copy;
        }).ToList();
        var already = selected.Count - fresh.Count;
        if (fresh.Count > 0 && !ChangeLists(c => c.Wanted.AddRange(fresh))) return;
        Log($"{fresh.Count} stamp(s) copied to the custom list" + (already > 0 ? $"; {already} were already on it." : "."));
        MessageBox.Show(this,
            $"{fresh.Count} stamp(s) copied to the custom list." + (already > 0 ? $"\n{already} were already on it." : ""),
            Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // ---- websites ------------------------------------------------------------------

    private void addSiteButton_Click(object sender, EventArgs e)
    {
        using var dialog = NewSiteForm(new SiteConfig { QueryFormat = _config.Settings.DefaultQueryFormat }, null);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (ChangeConfig(c => c.Sites.Add(dialog.Result)))
            Log($"Added website {dialog.Result.Name} ({(dialog.Result.Enabled ? "enabled" : "disabled")}).");
    }

    private void editSiteButton_Click(object sender, EventArgs e)
    {
        if (SelectedSite() is not { } original) return;
        using var dialog = NewSiteForm(original.Clone(), original.Name);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var index = _config.Sites.IndexOf(original);
        var renamed = !string.Equals(original.Name, dialog.Result.Name, StringComparison.OrdinalIgnoreCase);
        if (renamed) RenameInResults(original.Name, dialog.Result.Name);
        if (ChangeConfig(c => c.Sites[index] = dialog.Result))
            Log($"Updated website {dialog.Result.Name}.");
    }

    private void removeSiteButton_Click(object sender, EventArgs e)
    {
        if (SelectedSite() is not { } site) return;
        var answer = MessageBox.Show(this,
            $"Remove {site.Name} and its saved listings?", Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
        if (answer != DialogResult.OK) return;
        if (ChangeConfig(c => c.Sites.Remove(site)))
            Log($"Removed website {site.Name}.");
    }

    private void sitesList_ItemCheck(object sender, ItemCheckEventArgs e)
    {
        if (_refreshingSites) return;
        var site = (SiteConfig)sitesList.Items[e.Index].Tag;
        var enable = e.NewValue == CheckState.Checked;
        // The list re-announces existing ticks when its window handle is created; only act on real changes.
        if (enable == site.Enabled) return;
        if (enable && !site.IsSearchable)
        {
            e.NewValue = CheckState.Unchecked;
            ShowProblem($"{site.Name} cannot be enabled yet: it is not fully set up. Use Edit... and Research.");
            return;
        }

        site.Enabled = enable;
        try
        {
            _store.SaveConfig(_config);
            Log($"{site.Name} {(enable ? "enabled" : "disabled")}.");
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            site.Enabled = !enable;
            e.NewValue = e.CurrentValue;
            ShowProblem(ex.Message);
        }
    }

    private void sitesList_DoubleClick(object sender, EventArgs e) => editSiteButton_Click(sender, e);

    private SiteForm NewSiteForm(SiteConfig site, string? originalName)
    {
        var otherNames = _config.Sites.Select(s => s.Name)
            .Where(n => !string.Equals(n, originalName, StringComparison.OrdinalIgnoreCase));
        return new SiteForm(site, _config.Settings, SampleStamp(), _access, otherNames);
    }

    private WantedStamp SampleStamp() =>
        _config.Wanted.FirstOrDefault()
        ?? new WantedStamp { Country = _config.Settings.DefaultCountry, Number = _config.Settings.ResearchSampleNumber };

    private SiteConfig? SelectedSite() =>
        sitesList.SelectedItems.Count == 1 ? (SiteConfig)sitesList.SelectedItems[0].Tag : null;

    private void RenameInResults(string oldName, string newName)
    {
        foreach (var listing in _results.Listings.Where(l => string.Equals(l.Site, oldName, StringComparison.OrdinalIgnoreCase)))
            listing.Site = newName;
        if (_results.SiteStatus.Remove(oldName, out var status)) _results.SiteStatus[newName] = status;
    }

    private static string AccessName(AccessMode mode) => mode switch
    {
        AccessMode.Browser => "Browser",
        AccessMode.EbayApi => "eBay API",
        AccessMode.HipStampApi => "HipStamp API",
        _ => "Plain",
    };

    private void RefreshSites()
    {
        _refreshingSites = true;
        sitesList.BeginUpdate();
        sitesList.Items.Clear();
        foreach (var site in _config.Sites.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
        {
            var status = !site.IsSearchable ? "Not set up - use Edit..."
                : _results.SiteStatus.TryGetValue(site.Name, out var last)
                    ? $"{last.LastSearchUtc.ToLocalTime().ToString(TimeFormat)}  {last.Message}"
                    : "Not searched yet";
            sitesList.Items.Add(new ListViewItem(new[] { site.Name, AccessName(site.Access), status }) { Tag = site, Checked = site.Enabled });
        }
        sitesList.EndUpdate();
        _refreshingSites = false;
        RefreshSiteFilter();
    }

    // ---- configuration changes -----------------------------------------------------

    /// <summary>
    /// Applies a change, saves it, and drops saved listings the change orphaned.
    /// If the save fails the in-memory configuration is reloaded from disk so memory and file agree.
    /// </summary>
    private bool ChangeConfig(Action<AppConfig> change)
    {
        try
        {
            change(_config);
            _store.SaveConfig(_config);
            ResultMerger.Prune(_results, _config);
            _store.SaveResults(_results);
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            ShowProblem(ex.Message);
            ReloadFromDisk();
            return false;
        }
        finally
        {
            RefreshWanted();
            RefreshSites();
            RefreshResults();
        }
    }

    private void ReloadFromDisk()
    {
        try
        {
            _config = _store.LoadConfig();
            _results = _store.LoadResults();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Log("Could not reload saved data: " + ex.Message);
        }
    }

    // ---- searching -----------------------------------------------------------------

    private async void searchNow_Click(object sender, EventArgs e)
    {
        if (_searchCancel is not null) return;

        var sites = _config.Sites.Where(s => s.Enabled && s.IsSearchable).Select(s => s.Clone()).ToList();
        var wanted = _config.ActiveWanted.Where(w => w.Include).ToList();
        if (wanted.Count == 0 || sites.Count == 0)
        {
            ShowProblem(wanted.Count == 0
                ? "No stamp on the list in use is ticked for searching. Tick one (or Tick all) on the Wanted Stamps tab."
                : "No website is enabled. Add one on the Websites tab, research it, and tick it.");
            return;
        }

        // Searches done a short while ago are left alone, so a second run only does what is still owed.
        var settings = _config.Settings;
        var startedUtc = DateTime.UtcNow;
        var freshFor = skipFreshBox.Checked ? TimeSpan.FromHours(settings.SearchFreshHours) : TimeSpan.Zero;
        var before = _results;
        bool IsFresh(string site, string wantedKey) => ResultMerger.IsFresh(before, site, wantedKey, startedUtc, freshFor);
        var searches = sites.Count * wanted.Count;
        var skipped = sites.Sum(s => wanted.Count(w => IsFresh(s.Name, w.Key)));

        _searchCancel = new CancellationTokenSource();
        SetSearching(true);
        // A new search starts with an empty window; the listings come back when it ends (or is stopped).
        logBox.Clear();
        RefreshResults();
        Log($"Search started: {wanted.Count} stamp(s) on {sites.Count} website(s)." +
            (skipped > 0 ? $" {skipped} of {searches} search(es) were done within the last {settings.SearchFreshHours} hours and are skipped." : ""));
        var progress = new Progress<SearchProgress>(OnSearchProgress);

        // Finished searches collect here (the runner calls from several threads); the window thread saves them.
        var finished = new List<PairOutcome>();
        List<PairOutcome> Snapshot() { lock (finished) return finished.ToList(); }
        _saveSearchProgress = () => _store.SaveResults(ResultMerger.Merge(before, Snapshot(), _config, DateTime.UtcNow).Results);
        _sinceProgressSave.Restart();
        var cancelled = false;

        try
        {
            var runner = new SearchRunner(_access, settings);
            try
            {
                await runner.RunAsync(sites, wanted, progress, _searchCancel.Token,
                    new SearchRunOptions { IsFresh = IsFresh, OnOutcome = o => { lock (finished) finished.Add(o); } });
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
            }

            // Stopped or not, what was found is kept: the searches not reached stay as they were.
            var outcomes = Snapshot();
            var merge = ResultMerger.Merge(before, outcomes, _config, DateTime.UtcNow);
            _store.SaveResults(merge.Results);
            _results = merge.Results;

            var failed = outcomes.Count(o => !o.Success);
            var counts = $"{merge.Added} new" + (merge.Relisted > 0 ? $" ({merge.Relisted} relisted)" : "") +
                $", {merge.Removed} no longer listed and removed, {merge.Unchanged} unchanged.";
            if (cancelled)
                Log($"Search cancelled after {outcomes.Count} of {searches - skipped} search(es); what they found is saved: {counts}" +
                    (skipFreshBox.Checked ? " Search Now carries on with the rest." : ""));
            else
                Log($"Search finished: {counts}" +
                    (failed > 0 ? $" {failed} search(es) FAILED; {merge.CarriedOver} earlier listing(s) kept. Search Now tries those again." : "") +
                    (skipped == searches ? $" Nothing was searched: every search was done within the last {settings.SearchFreshHours} hours. Untick \"{skipFreshBox.Text}\" to search anyway." : ""));
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Log("Search results could NOT be saved: " + ex.Message);
            ReloadFromDisk();
        }
        finally
        {
            _saveSearchProgress = null;
            _searchCancel.Dispose();
            _searchCancel = null;
            if (_closeAfterSearch) Close();
            else
            {
                SetSearching(false);
                RefreshSites();
                RefreshResults();
            }
        }
    }

    private void OnSearchProgress(SearchProgress progress)
    {
        if (IsDisposed || _searchCancel is null) return;
        progressBar.Maximum = Math.Max(1, progress.Total);
        progressBar.Value = Math.Min(progress.Done, progressBar.Maximum);
        statusLabel.Text = progress.Message;
        if (!progress.Message.EndsWith("...")) Log(progress.Message);
        SaveSearchProgressWhenDue();
    }

    /// <summary>Writes what the running search has found so far, so a stop, a crash or a power cut loses a minute at most.</summary>
    private void SaveSearchProgressWhenDue()
    {
        if (_saveSearchProgress is null || _sinceProgressSave.Elapsed.TotalSeconds < _config.Settings.SearchSaveEverySeconds) return;
        _sinceProgressSave.Restart();
        try
        {
            _saveSearchProgress();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Log("The search carries on, but its progress could NOT be saved just now: " + ex.Message);
        }
    }

    private void skipFreshBox_CheckedChanged(object? sender, EventArgs e)
    {
        if (_view.SkipFreshSearches == skipFreshBox.Checked) return;
        _view.SkipFreshSearches = skipFreshBox.Checked;
        SaveView();
    }

    private void cancelSearch_Click(object sender, EventArgs e)
    {
        if (_searchCancel is null) return;
        _searchCancel.Cancel();
        statusLabel.Text = "Cancelling...";
    }

    private void SetSearching(bool searching)
    {
        searchButton.Enabled = searchNowItem.Enabled = !searching;
        cancelButton.Enabled = cancelItem.Enabled = searching;
        ebayKeysItem.Enabled = hipStampKeyItem.Enabled = !searching;
        clearResultsButton.Enabled = !searching;
        skipFreshBox.Enabled = !searching;
        topicButton.Enabled = topicItem.Enabled = !searching;
        leftTabs.Enabled = !searching;
        progressBar.Visible = searching;
        if (!searching) progressBar.Value = 0;
    }

    // ---- results -------------------------------------------------------------------

    /// <summary>
    /// The saved listings that can be shown: for ticked stamps, not an unwanted kind of item
    /// (baseball cards...), and each listing once even when it was found for several stamps.
    /// </summary>
    private List<Listing> ShowableListings()
    {
        var ticked = _config.ActiveWanted.Where(w => w.Include).Select(w => w.Key).ToHashSet();
        return ListingDuplicates.Distinct(
            _results.Listings.Where(l => ticked.Contains(l.WantedKey) && !_classifier.IsExcluded(l.Title)), _config.ActiveWanted);
    }

    private void RefreshResults()
    {
        if (_searchCancel is not null)
        {
            resultsGrid.Rows.Clear();
            resultsGrid.Visible = false;
            emptyLabel.Text = "Searching...\nResults appear here when the search finishes.";
            emptyLabel.Visible = true;
            return;
        }

        // The counts beside the wanted stamps follow the results; re-sort only when the list is in scarcity order.
        if (ShowAvailability() && wantedGrid.SortedColumn == wantedListingsColumn) ApplyWantedSort();

        // Not shown or counted: listings for stamps unticked in the Search column, and unwanted
        // kinds of item (baseball cards...).
        var ticked = _config.ActiveWanted.Where(w => w.Include).Select(w => w.Key).ToHashSet();
        var all = ShowableListings();
        var stamp = RefreshStampFilter();
        var numbers = _config.ActiveWanted.GroupBy(w => w.Key).ToDictionary(g => g.Key, g => g.First().Number);
        var traits = all.ToDictionary(l => l, l => _classifier.Classify(l, WantedNumberOf(l, numbers)));
        var hiddenSites = new HashSet<string>(_view.HiddenSites, StringComparer.OrdinalIgnoreCase);
        var findWords = TextFilter.Words(resultsFindBox.Text);
        var listedRange = ListedFilter.Range(_view.Listed, DateTime.Today, _config.Settings, _view.CustomFrom, _view.CustomTo);
        var matching = all
            .Where(l => _view.Conditions.Contains(traits[l].Condition) && _view.Types.Contains(traits[l].Type))
            .Where(l => !hiddenSites.Contains(l.Site) && ListedFilter.Shows(listedRange, l))
            .Where(l => TextFilter.Matches(findWords, l.Title, l.WantedKey, l.Site, l.Seller, l.Price))
            .ToList();
        var shown = matching
            .Where(l => stamp is null || l.WantedKey == stamp)
            .Where(l => !newOnlyBox.Checked || l.IsNew)
            .OrderByDescending(l => l.IsNew)
            .ThenBy(l => l.WantedKey, new NaturalComparer())
            .ThenBy(l => l.Site, StringComparer.OrdinalIgnoreCase)
            .ThenBy(l => l.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        resultsGrid.SuspendLayout();
        resultsGrid.Rows.Clear();
        foreach (var listing in shown)
        {
            var index = resultsGrid.Rows.Add(
                listing.IsNew ? NewMarker : "", listing.Id, listing.WantedKey, listing.Site, listing.Seller,
                LabelOf(ConditionChoices, traits[listing].Condition), LabelOf(TypeChoices, traits[listing].Type), listing.Title, listing.Price,
                traits[listing].Quantity?.ToString() ?? "", traits[listing].Quantity is { } copies ? PriceText.Each(listing.Price, copies) : "",
                listing.ListedUtc?.ToLocalTime().ToString(DateFormat) ?? "",
                listing.FirstSeenUtc.ToLocalTime().ToString(TimeFormat), OpenListingText);
            var row = resultsGrid.Rows[index];
            row.Tag = listing;
            row.Cells[quantityColumn.Index].Tag = traits[listing].Quantity;
            row.Cells[urlColumn.Index].ToolTipText = listing.Url;
            // A collection or lot is red whether new or not (new stays bold); a number range is not.
            var group = traits[listing].Type == ListingType.Collection && !traits[listing].IsRange;
            if (group) row.DefaultCellStyle.BackColor = _groupColor;
            if (!listing.IsNew) continue;
            if (!group) row.DefaultCellStyle.BackColor = _newColor;
            row.DefaultCellStyle.Font = _newFont;
        }
        resultsGrid.ResumeLayout();
        ApplySort();
        resultsGrid.ClearSelection();
        resultsCountLabel.Text = all.Count == 0 ? "" : $"Showing {shown.Count} of {all.Count} found";

        emptyLabel.Text = all.Count > 0 && matching.Count == 0
            ? $"None of the {all.Count} listing(s) match the filters above.\nWiden them, or click Reset filters, to see the listings."
            : stamp is not null && all.Count > 0 && !newOnlyBox.Checked
            ? $"No listings for {stamp}.\nChoose '{AllStampsChoice}' in the Stamp box to see every listing."
            : EmptyMessage(all.Count);
        emptyLabel.Visible = shown.Count == 0;
        resultsGrid.Visible = shown.Count > 0;

        if (_searchCancel is null)
        {
            var last = _results.LastSearchUtc is { } when
                ? "Last search: " + when.ToLocalTime().ToString(TimeFormat)
                : "No search has been run yet";
            var hidden = all.Count - matching.Count;
            statusLabel.Text = $"{matching.Count} listing(s), {matching.Count(l => l.IsNew)} new"
                + (hidden > 0 ? $" ({hidden} more hidden by the filters above the list)" : "") + $".  {last}.";
        }
    }

    private string EmptyMessage(int totalListings)
    {
        if (_config.ActiveWanted.Count == 0) return "No wanted stamps yet.\nAdd Scott numbers on the Wanted Stamps tab.";
        if (_config.Sites.Count == 0) return "No websites yet.\nOn the Websites tab click Add..., type the site's name, and click Research.";
        if (!_config.Sites.Any(s => s.Enabled)) return "No website is enabled.\nTick a website on the Websites tab (use Edit... if it is not set up).";
        if (_results.LastSearchUtc is null) return "Ready.\nClick Search Now.";
        if (totalListings > 0) return "The last search found nothing new.\nUntick 'New only' to see every listing.";
        return "The last search found no listings for your wanted stamps.";
    }

    private void newOnlyBox_CheckedChanged(object sender, EventArgs e)
    {
        if (!_refreshingFilter) RefreshResults();
    }

    // ---- sorting -------------------------------------------------------------------

    /// <summary>Puts the rows in the order the user last chose by clicking a column heading, if any.</summary>
    private void ApplySort()
    {
        foreach (DataGridViewColumn column in resultsGrid.Columns) column.HeaderCell.SortGlyphDirection = SortOrder.None;
        if (resultsGrid.Columns[_view.SortColumn] is not { SortMode: DataGridViewColumnSortMode.Automatic } chosen) return;
        _applyingSort = true;
        resultsGrid.Sort(chosen, _view.SortDescending ? System.ComponentModel.ListSortDirection.Descending : System.ComponentModel.ListSortDirection.Ascending);
        _applyingSort = false;
    }

    /// <summary>Numbers, prices, dates and Scott numbers sort by value, not as text; ties keep listing-ID order.</summary>
    private void resultsGrid_SortCompare(object sender, DataGridViewSortCompareEventArgs e)
    {
        if (resultsGrid.Rows[e.RowIndex1].Tag is not Listing a || resultsGrid.Rows[e.RowIndex2].Tag is not Listing b) return;
        var column = e.Column;
        var result =
            column == idColumn ? 0
            : column == stampColumn ? new NaturalComparer().Compare(a.WantedKey, b.WantedKey)
            : column == priceColumn ? Nullable.Compare(PriceText.Value(a.Price), PriceText.Value(b.Price))
            : column == quantityColumn ? Nullable.Compare(QuantityAt(e.RowIndex1), QuantityAt(e.RowIndex2))
            : column == eachColumn ? Nullable.Compare(PriceText.EachValue(a.Price, QuantityAt(e.RowIndex1)), PriceText.EachValue(b.Price, QuantityAt(e.RowIndex2)))
            : column == listedColumn ? Nullable.Compare(a.ListedUtc, b.ListedUtc)
            : column == firstSeenColumn ? a.FirstSeenUtc.CompareTo(b.FirstSeenUtc)
            : string.Compare(Convert.ToString(e.CellValue1), Convert.ToString(e.CellValue2), StringComparison.CurrentCultureIgnoreCase);
        e.SortResult = result != 0 ? result : a.Id.CompareTo(b.Id);
        e.Handled = true;
    }

    private int? QuantityAt(int rowIndex) => resultsGrid.Rows[rowIndex].Cells[quantityColumn.Index].Tag as int?;

    /// <summary>Remembers the column the user clicked so the order survives filtering, searches and restarts.</summary>
    private void resultsGrid_Sorted(object? sender, EventArgs e)
    {
        if (_applyingSort || resultsGrid.SortedColumn is not { } column) return;
        _view.SortColumn = column.Name;
        _view.SortDescending = resultsGrid.SortOrder == SortOrder.Descending;
        SaveView();
        resultsGrid.ClearSelection();
    }

    private void defaultOrderItem_Click(object sender, EventArgs e)
    {
        _view.SortColumn = "";
        _view.SortDescending = false;
        SaveView();
        RefreshResults();
    }

    private void resetFiltersLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        var defaults = new ViewState();
        _refreshingFilter = true;
        foreach (var box in conditionFlow.Controls.OfType<CheckBox>()) box.Checked = defaults.Conditions.Contains((StampCondition)box.Tag);
        foreach (var box in typeFlow.Controls.OfType<CheckBox>()) box.Checked = defaults.Types.Contains((ListingType)box.Tag);
        foreach (var box in websiteFlow.Controls.OfType<CheckBox>()) box.Checked = true;
        listedBox.SelectedIndex = Array.FindIndex(ListedChoices, c => c.Value == defaults.Listed);
        newOnlyBox.Checked = false;
        resultsFindBox.Clear();
        if (stampFilterBox.Items.Count > 0) stampFilterBox.SelectedIndex = 0;
        ShowCustomDates();
        _refreshingFilter = false;
        filterBox_CheckedChanged(sender, e);
    }

    /// <summary>
    /// Rebuilds the stamp drop-down from the wanted stamps ticked for searching, keeping the current
    /// choice when it is still ticked. Returns the stamp to show, or null for all.
    /// </summary>
    private string? RefreshStampFilter()
    {
        var chosen = stampFilterBox.SelectedIndex > 0 ? (string)stampFilterBox.SelectedItem : null;
        var keys = _config.ActiveWanted.Where(w => w.Include).Select(w => w.Key)
            .OrderBy(k => k, new NaturalComparer())
            .ToList();

        _refreshingFilter = true;
        stampFilterBox.Items.Clear();
        stampFilterBox.Items.Add(AllStampsChoice);
        stampFilterBox.Items.AddRange(keys.Cast<object>().ToArray());
        stampFilterBox.SelectedIndex = chosen is null ? 0 : Math.Max(0, keys.IndexOf(chosen) + 1);
        _refreshingFilter = false;
        return stampFilterBox.SelectedIndex > 0 ? (string)stampFilterBox.SelectedItem : null;
    }

    /// <summary>The Scott number a listing was found for; for a stamp since removed, the end of its key ("US 65").</summary>
    private static string WantedNumberOf(Listing listing, IReadOnlyDictionary<string, string> numbers) =>
        numbers.TryGetValue(listing.WantedKey, out var number) ? number : listing.WantedKey[(listing.WantedKey.LastIndexOf(' ') + 1)..];

    private static string LabelOf<T>((T Value, string Label, string Hint)[] choices, T value) where T : struct =>
        choices.First(c => EqualityComparer<T>.Default.Equals(c.Value, value)).Label;

    private void AddFilterBox(FlowLayoutPanel flow, string label, object value, bool ticked, string hint = "")
    {
        var box = new CheckBox { Text = label, Tag = value, Checked = ticked, AutoSize = true, Margin = FilterBoxMargin };
        if (hint.Length > 0) toolTip.SetToolTip(box, hint);
        box.CheckedChanged += filterBox_CheckedChanged;
        flow.Controls.Add(box);
    }

    /// <summary>One tick box per configured website, ticked unless the user hid that website. Rebuilt when the website list changes.</summary>
    private void RefreshSiteFilter()
    {
        var hidden = new HashSet<string>(_view.HiddenSites, StringComparer.OrdinalIgnoreCase);
        _refreshingFilter = true;
        foreach (var old in websiteFlow.Controls.OfType<CheckBox>().ToList())
        {
            websiteFlow.Controls.Remove(old);
            old.Dispose();
        }
        foreach (var site in _config.Sites.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
            AddFilterBox(websiteFlow, site.Name, site.Name, !hidden.Contains(site.Name));
        _refreshingFilter = false;
        websiteGroup.Visible = _config.Sites.Count > 0;
    }

    private DateTime InPickerRange(DateTime day) =>
        day < listedFromPicker.MinDate ? listedFromPicker.MinDate : day > listedFromPicker.MaxDate ? listedFromPicker.MaxDate : day.Date;

    private void ShowCustomDates() =>
        listedFromPicker.Visible = listedToLabel.Visible = listedToPicker.Visible = ListedChoices[listedBox.SelectedIndex].Value == ListedWithin.Custom;

    private void listedFilter_Changed(object? sender, EventArgs e)
    {
        if (_refreshingFilter || listedBox.SelectedIndex < 0) return;
        ShowCustomDates();
        filterBox_CheckedChanged(sender, e);
    }

    /// <summary>Applies the filters above the results and remembers them for the next search and the next start.</summary>
    private void filterBox_CheckedChanged(object? sender, EventArgs e)
    {
        if (_refreshingFilter) return;
        _view.Conditions = conditionFlow.Controls.OfType<CheckBox>().Where(b => b.Checked).Select(b => (StampCondition)b.Tag).ToList();
        _view.Types = typeFlow.Controls.OfType<CheckBox>().Where(b => b.Checked).Select(b => (ListingType)b.Tag).ToList();
        _view.HiddenSites = websiteFlow.Controls.OfType<CheckBox>().Where(b => !b.Checked).Select(b => (string)b.Tag).ToList();
        _view.Listed = ListedChoices[Math.Max(0, listedBox.SelectedIndex)].Value;
        _view.CustomFrom = listedFromPicker.Value.Date;
        _view.CustomTo = listedToPicker.Value.Date;
        SaveView();
        RefreshResults();
    }

    private void SaveView()
    {
        try
        {
            _store.SaveView(_view);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Log("The filter and sort choices could not be remembered: " + ex.Message);
        }
    }

    private void stampFilterBox_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (!_refreshingFilter) RefreshResults();
    }

    // ---- export ------------------------------------------------------------------

    /// <summary>
    /// Saves the listings on show as an Excel workbook: the same rows, columns and order as the
    /// results list, so the filters and the sort apply. Each row links to its listing.
    /// </summary>
    private void exportResults_Click(object? sender, EventArgs e)
    {
        if (_searchCancel is not null) return;
        var rows = resultsGrid.Rows.Cast<DataGridViewRow>().Where(r => r.Tag is Listing).ToList();
        if (rows.Count == 0)
        {
            ShowProblem("There are no listings on show to export. Run a search, or widen the filters above the list.");
            return;
        }

        var listName = _config.ActiveChecklist?.Name ?? CustomListName;
        var safeName = string.Concat(listName.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? ' ' : c)).Trim();
        using var dialog = new SaveFileDialog
        {
            Title = "Export the listings shown",
            Filter = "Excel workbook (*.xlsx)|*.xlsx",
            DefaultExt = "xlsx",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"StampFinder {safeName} {DateTime.Now.ToString(ExportDateFormat)}.xlsx",
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var columns = resultsGrid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToList();
        var headers = columns.Select(c => c == newColumn ? ExportNewHeading : c == urlColumn ? ExportLinkHeading : c.HeaderText)
            .Append(ExportListingsHeading).Append(ExportPictureHeading).ToList();
        // Two columns only the spreadsheet has: how many listings the row's stamp has (the wanted
        // list's Listings figure, so the filters do not change it) and the listing's own picture.
        var counts = StampAvailability.Counts(_results.Listings, _classifier.IsExcluded);
        var table = rows.Select(row =>
        {
            var listing = (Listing)row.Tag!;
            var stampListings = counts.GetValueOrDefault(listing.WantedKey);
            var hasPicture = SearchUrlBuilder.IsHttpUrl(listing.ImageUrl, out _);
            return (IReadOnlyList<SheetCell>)columns.Select(c =>
                c == urlColumn ? new SheetCell(listing.Url, listing.Url)
                : c == idColumn ? new SheetCell(listing.Id.ToString(), Number: listing.Id)
                : c == quantityColumn && row.Cells[c.Index].Tag is int copies ? new SheetCell(copies.ToString(), Number: copies)
                : c == titleColumn ? new SheetCell(listing.Title, listing.Url)
                : new SheetCell(Convert.ToString(row.Cells[c.Index].Value) ?? ""))
                .Append(new SheetCell(stampListings.ToString(), Number: stampListings))
                .Append(hasPicture ? new SheetCell(listing.ImageUrl, listing.ImageUrl) : new SheetCell(""))
                .ToList();
        }).ToList();

        try
        {
            XlsxWriter.Write(dialog.FileName, listName, headers, table);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowProblem($"The spreadsheet could not be saved: {ex.Message}\n\nIf it is open in Excel, close it there and export again.");
            return;
        }

        var found = ShowableListings().Count;
        var left = found - rows.Count;
        Log($"Exported {rows.Count} listing(s) to {dialog.FileName}.");
        var answer = MessageBox.Show(this,
            $"{rows.Count} listing(s) saved to\n{dialog.FileName}"
            + (left > 0 ? $"\n\n{left} more listing(s) are hidden by the filters and were not exported." : "")
            + "\n\nOpen it now?",
            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Information);
        if (answer != DialogResult.Yes) return;
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            ShowProblem("The spreadsheet was saved but could not be opened: " + ex.Message);
        }
    }

    private void clearResultsButton_Click(object sender, EventArgs e)
    {
        if (_searchCancel is not null) return;
        if (_results.Listings.Count > 0)
        {
            var answer = MessageBox.Show(this,
                $"Remove all {_results.Listings.Count} saved listing(s)?\n\nThe next search will show everything it finds as NEW.",
                Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
            if (answer != DialogResult.OK) return;
        }

        var removed = _results.Listings.Count;
        try
        {
            _results.Listings.Clear();
            _results.Searched.Clear();   // nothing is saved any more, so nothing counts as searched recently
            _store.SaveResults(_results);
            logBox.Clear();
            Log($"Results cleared: {removed} saved listing(s) removed.");
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            ShowProblem("The results could NOT be cleared: " + ex.Message);
            ReloadFromDisk();
        }
        RefreshResults();
    }

    private void resultsGrid_CellContentClick(object sender, DataGridViewCellEventArgs e)
    {
        if (e.ColumnIndex == urlColumn.Index) OpenListing(e.RowIndex);
    }

    private void resultsGrid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
    {
        if (e.ColumnIndex != urlColumn.Index) OpenListing(e.RowIndex);
    }

    private void copyLinkItem_Click(object sender, EventArgs e)
    {
        if (resultsGrid.CurrentRow?.Tag is Listing listing) Clipboard.SetText(listing.Url);
    }

    private void resultsGrid_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
            resultsGrid.CurrentCell = resultsGrid.Rows[e.RowIndex].Cells[Math.Max(0, e.ColumnIndex)];
    }

    /// <summary>Opens the listing's own page on the website in the default browser.</summary>
    private void OpenListing(int rowIndex)
    {
        if (rowIndex < 0 || resultsGrid.Rows[rowIndex].Tag is not Listing listing) return;
        if (!SearchUrlBuilder.IsHttpUrl(listing.Url, out var uri))
        {
            ShowProblem("This listing's address is not a web address, so it was not opened.");
            return;
        }
        OpenWithShell(uri.AbsoluteUri);
    }

    // ---- misc ----------------------------------------------------------------------

    private void openDataFolderItem_Click(object sender, EventArgs e) => OpenWithShell(_store.Home);

    private void ebayKeysItem_Click(object sender, EventArgs e)
    {
        using var dialog = new EbayKeysForm(_credentials);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        _ebay.ForgetToken();
        Log(_credentials.Get() is null ? "eBay API keys removed." : "eBay API keys saved (secret stored encrypted).");
    }

    private void hipStampKeyItem_Click(object sender, EventArgs e)
    {
        if (_searchCancel is not null) return;
        using var dialog = new HipStampKeyForm(_credentials, _config.Settings.HipStampApiDocsUrl);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (_credentials.GetHipStampKey() is null)
        {
            Log("HipStamp API key removed.");
            return;
        }
        Log("HipStamp API key saved (stored encrypted).");
        OfferHipStampApi();
    }

    /// <summary>
    /// With a key stored, a HipStamp website still read as pages can use the API instead. The
    /// owner decides: nothing about a website changes without a yes.
    /// </summary>
    private void OfferHipStampApi()
    {
        var hosts = _config.Settings.HipStampHosts;
        var sites = _config.Sites
            .Where(s => !s.IsService && Uri.TryCreate(s.HomeUrl, UriKind.Absolute, out var home) && hosts.Contains(home.Host, StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (sites.Count == 0) return;
        var names = string.Join(", ", sites.Select(s => s.Name));
        var answer = MessageBox.Show(this,
            $"Search {names} through the HipStamp API from now on?\n\n" +
            "It is faster than reading the pages in the built-in browser and needs no bot checks. " +
            "The website's other settings are kept, so it can be switched back under Websites > Edit...",
            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;
        if (ChangeConfig(_ => sites.ForEach(s => s.Access = AccessMode.HipStampApi)))
            Log($"{names} is now searched through the HipStamp API.");
    }

    private async void browserWindowItem_Click(object sender, EventArgs e)
    {
        try
        {
            await _browser.ShowWindowAsync(this);
        }
        catch (Exception ex)
        {
            // Boundary catch: WebView2 start-up can fail in several ways (runtime missing, profile locked).
            ShowProblem("The built-in browser could not start: " + ex.Message +
                        "\nIt needs the Microsoft Edge WebView2 Runtime, which is normally part of Windows 11.");
        }
    }

    private void exitItem_Click(object sender, EventArgs e) => Close();

    private void OpenWithShell(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            ShowProblem($"Could not open {target}: {ex.Message}");
        }
    }

    private void ShowProblem(string message)
    {
        Log(message.Replace("\n", " "));
        MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void Log(string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}";
        try
        {
            _fileLog.Append(line);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            line += $"  [log file not written: {ex.Message}]";
        }

        if (IsDisposed) return;
        logBox.AppendText(line + Environment.NewLine);
        var max = _config.Settings.MaxLogLines;
        if (logBox.Lines.Length > max + LogTrimSlack)
        {
            logBox.Lines = logBox.Lines[^max..];
            logBox.SelectionStart = logBox.TextLength;
            logBox.ScrollToCaret();
        }
    }

    private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (_searchCancel is null) return;
        // Let the running search unwind before the window (and its HttpClient) goes away.
        e.Cancel = true;
        _closeAfterSearch = true;
        _searchCancel.Cancel();
        statusLabel.Text = "Stopping the search before closing...";
    }

    private void MainForm_FormClosed(object sender, FormClosedEventArgs e)
    {
        _fetcher.Dispose();
        _browser.Dispose();
        _ebay.Dispose();
        _hipStamp.Dispose();
        _newFont.Dispose();
    }

    // The grid selects its first row when first shown, which would paint over the "new" highlight.
    private void MainForm_Shown(object sender, EventArgs e)
    {
        resultsGrid.ClearSelection();
        _refreshingWanted = true;
        wantedGrid.ClearSelection();
        _refreshingWanted = false;
        // The grid selected its first row while the window opened and copied it into the boxes; start blank instead.
        countryBox.Text = _config.Settings.DefaultCountry;
        numberBox.Clear();
        notesBox.Clear();
    }

    /// <summary>Orders Scott numbers the way a catalogue does: 9 before 65 before 100.</summary>
    private sealed class NaturalComparer : IComparer<string>
    {
        public int Compare(string? x, string? y)
        {
            [System.Runtime.InteropServices.DllImport("shlwapi.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
            static extern int StrCmpLogicalW(string a, string b);
            return StrCmpLogicalW(x ?? "", y ?? "");
        }
    }
}
