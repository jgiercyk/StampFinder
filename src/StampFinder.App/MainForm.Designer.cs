namespace StampFinder.App;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this.menuStrip = new System.Windows.Forms.MenuStrip();
        this.fileMenu = new System.Windows.Forms.ToolStripMenuItem();
        this.openDataFolderItem = new System.Windows.Forms.ToolStripMenuItem();
        this.ebayKeysItem = new System.Windows.Forms.ToolStripMenuItem();
        this.hipStampKeyItem = new System.Windows.Forms.ToolStripMenuItem();
        this.exitItem = new System.Windows.Forms.ToolStripMenuItem();
        this.viewMenu = new System.Windows.Forms.ToolStripMenuItem();
        this.browserWindowItem = new System.Windows.Forms.ToolStripMenuItem();
        this.resultsMenu = new System.Windows.Forms.ContextMenuStrip();
        this.copyLinkItem = new System.Windows.Forms.ToolStripMenuItem();
        this.siteAccessColumn = new System.Windows.Forms.ColumnHeader();
        this.searchMenu = new System.Windows.Forms.ToolStripMenuItem();
        this.searchNowItem = new System.Windows.Forms.ToolStripMenuItem();
        this.skipFreshBox = new System.Windows.Forms.CheckBox();
        this.cancelItem = new System.Windows.Forms.ToolStripMenuItem();
        this.toolTip = new System.Windows.Forms.ToolTip(this.components);
        this.commandBar = new System.Windows.Forms.Panel();
        this.commandBarLine = new System.Windows.Forms.Panel();
        this.searchButton = new System.Windows.Forms.Button();
        this.cancelButton = new System.Windows.Forms.Button();
        this.clearResultsButton = new System.Windows.Forms.Button();
        this.exportButton = new System.Windows.Forms.Button();
        this.exportItem = new System.Windows.Forms.ToolStripMenuItem();
        this.topicButton = new System.Windows.Forms.Button();
        this.topicItem = new System.Windows.Forms.ToolStripMenuItem();
        this.importChecklistItem = new System.Windows.Forms.ToolStripMenuItem();
        this.catalogTopicItem = new System.Windows.Forms.ToolStripMenuItem();
        this.catalogTopicLink = new System.Windows.Forms.LinkLabel();
        this.updateListLink = new System.Windows.Forms.LinkLabel();
        this.listPanel = new System.Windows.Forms.Panel();
        this.listLabel = new System.Windows.Forms.Label();
        this.countryFilterLabel = new System.Windows.Forms.Label();
        this.countryFilterBox = new System.Windows.Forms.ComboBox();
        this.listBox = new System.Windows.Forms.ComboBox();
        this.importListLink = new System.Windows.Forms.LinkLabel();
        this.removeListLink = new System.Windows.Forms.LinkLabel();
        this.copyToCustomButton = new System.Windows.Forms.Button();
        this.checklistHintLabel = new System.Windows.Forms.Label();
        this.resultsHeader = new System.Windows.Forms.Panel();
        this.resultsTitleLabel = new System.Windows.Forms.Label();
        this.resultsCountLabel = new System.Windows.Forms.Label();
        this.resetFiltersLink = new System.Windows.Forms.LinkLabel();
        this.resultsFindPanel = new System.Windows.Forms.Panel();
        this.resultsFindLabel = new System.Windows.Forms.Label();
        this.resultsFindBox = new System.Windows.Forms.TextBox();
        this.wantedFindLabel = new System.Windows.Forms.Label();
        this.wantedFindBox = new System.Windows.Forms.TextBox();
        this.showGroup = new System.Windows.Forms.GroupBox();
        this.showFlow = new System.Windows.Forms.FlowLayoutPanel();
        this.stampFilterBox = new System.Windows.Forms.ComboBox();
        this.newOnlyBox = new System.Windows.Forms.CheckBox();
        this.logHeaderLabel = new System.Windows.Forms.Label();
        this.defaultOrderItem = new System.Windows.Forms.ToolStripMenuItem();
        this.statusStrip = new System.Windows.Forms.StatusStrip();
        this.statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
        this.progressBar = new System.Windows.Forms.ToolStripProgressBar();
        this.mainSplit = new System.Windows.Forms.SplitContainer();
        this.leftTabs = new System.Windows.Forms.TabControl();
        this.wantedTab = new System.Windows.Forms.TabPage();
        this.wantedGrid = new System.Windows.Forms.DataGridView();
        this.wantedIncludeColumn = new System.Windows.Forms.DataGridViewCheckBoxColumn();
        this.wantedCountryColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.wantedNumberColumn = new System.Windows.Forms.DataGridViewLinkColumn();
        this.wantedListingsColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.wantedNotesColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.wantedHintLabel = new System.Windows.Forms.Label();
        this.updateWantedButton = new System.Windows.Forms.Button();
        this.wantedPanel = new System.Windows.Forms.Panel();
        this.countryLabel = new System.Windows.Forms.Label();
        this.countryBox = new System.Windows.Forms.TextBox();
        this.numberLabel = new System.Windows.Forms.Label();
        this.numberBox = new System.Windows.Forms.TextBox();
        this.notesLabel = new System.Windows.Forms.Label();
        this.notesBox = new System.Windows.Forms.TextBox();
        this.addWantedButton = new System.Windows.Forms.Button();
        this.removeWantedButton = new System.Windows.Forms.Button();
        this.sitesTab = new System.Windows.Forms.TabPage();
        this.sitesList = new System.Windows.Forms.ListView();
        this.siteNameColumn = new System.Windows.Forms.ColumnHeader();
        this.siteStatusColumn = new System.Windows.Forms.ColumnHeader();
        this.sitesHintLabel = new System.Windows.Forms.Label();
        this.sitesPanel = new System.Windows.Forms.Panel();
        this.addSiteButton = new System.Windows.Forms.Button();
        this.editSiteButton = new System.Windows.Forms.Button();
        this.removeSiteButton = new System.Windows.Forms.Button();
        this.rightSplit = new System.Windows.Forms.SplitContainer();
        this.resultsGrid = new System.Windows.Forms.DataGridView();
        this.newColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.stampColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.siteColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.sellerColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.conditionColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.typeColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.filterPanel = new System.Windows.Forms.FlowLayoutPanel();
        this.conditionGroup = new System.Windows.Forms.GroupBox();
        this.conditionFlow = new System.Windows.Forms.FlowLayoutPanel();
        this.typeGroup = new System.Windows.Forms.GroupBox();
        this.typeFlow = new System.Windows.Forms.FlowLayoutPanel();
        this.websiteGroup = new System.Windows.Forms.GroupBox();
        this.websiteFlow = new System.Windows.Forms.FlowLayoutPanel();
        this.listedGroup = new System.Windows.Forms.GroupBox();
        this.listedFlow = new System.Windows.Forms.FlowLayoutPanel();
        this.listedBox = new System.Windows.Forms.ComboBox();
        this.listedFromPicker = new System.Windows.Forms.DateTimePicker();
        this.listedToLabel = new System.Windows.Forms.Label();
        this.listedToPicker = new System.Windows.Forms.DateTimePicker();
        this.idColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.listedColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.titleColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.priceColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.quantityColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.eachColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.firstSeenColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.urlColumn = new System.Windows.Forms.DataGridViewLinkColumn();
        this.emptyLabel = new System.Windows.Forms.Label();
        this.logBox = new System.Windows.Forms.TextBox();
        this.menuStrip.SuspendLayout();
        this.commandBar.SuspendLayout();
        this.statusStrip.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.mainSplit)).BeginInit();
        this.mainSplit.Panel1.SuspendLayout();
        this.mainSplit.Panel2.SuspendLayout();
        this.mainSplit.SuspendLayout();
        this.leftTabs.SuspendLayout();
        this.wantedTab.SuspendLayout();
        this.wantedPanel.SuspendLayout();
        this.sitesTab.SuspendLayout();
        this.sitesPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.rightSplit)).BeginInit();
        this.rightSplit.Panel1.SuspendLayout();
        this.rightSplit.Panel2.SuspendLayout();
        this.rightSplit.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.resultsGrid)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.wantedGrid)).BeginInit();
        this.SuspendLayout();
        //
        // menuStrip
        //
        this.menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fileMenu,
            this.searchMenu,
            this.viewMenu});
        this.menuStrip.Location = new System.Drawing.Point(0, 0);
        this.menuStrip.Name = "menuStrip";
        this.menuStrip.Size = new System.Drawing.Size(1184, 24);
        this.menuStrip.TabIndex = 0;
        //
        // fileMenu
        //
        this.fileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.openDataFolderItem,
            this.importChecklistItem,
            this.catalogTopicItem,
            this.exportItem,
            this.ebayKeysItem,
            this.hipStampKeyItem,
            this.exitItem});
        this.importChecklistItem.Name = "importChecklistItem";
        this.importChecklistItem.Size = new System.Drawing.Size(180, 22);
        this.importChecklistItem.Text = "&Import ATA Checklist...";
        this.importChecklistItem.Click += new System.EventHandler(this.importChecklist_Click);
        this.catalogTopicItem.Name = "catalogTopicItem";
        this.catalogTopicItem.Size = new System.Drawing.Size(180, 22);
        this.catalogTopicItem.Text = "List from a &Mystic Topic...";
        this.catalogTopicItem.Click += new System.EventHandler(this.catalogTopic_Click);
        this.exportItem.Name = "exportItem";
        this.exportItem.Size = new System.Drawing.Size(180, 22);
        this.exportItem.Text = "&Export Results to Excel...";
        this.exportItem.Click += new System.EventHandler(this.exportResults_Click);
        this.fileMenu.Name = "fileMenu";
        this.fileMenu.Size = new System.Drawing.Size(37, 20);
        this.fileMenu.Text = "&File";
        //
        // openDataFolderItem
        //
        this.openDataFolderItem.Name = "openDataFolderItem";
        this.openDataFolderItem.Size = new System.Drawing.Size(180, 22);
        this.openDataFolderItem.Text = "Open &Data Folder";
        this.openDataFolderItem.Click += new System.EventHandler(this.openDataFolderItem_Click);
        //
        // exitItem
        //
        this.ebayKeysItem.Name = "ebayKeysItem";
        this.ebayKeysItem.Size = new System.Drawing.Size(180, 22);
        this.ebayKeysItem.Text = "eBay API &Keys...";
        this.ebayKeysItem.Click += new System.EventHandler(this.ebayKeysItem_Click);
        this.hipStampKeyItem.Name = "hipStampKeyItem";
        this.hipStampKeyItem.Size = new System.Drawing.Size(180, 22);
        this.hipStampKeyItem.Text = "&HipStamp API Key...";
        this.hipStampKeyItem.Click += new System.EventHandler(this.hipStampKeyItem_Click);
        this.viewMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.browserWindowItem});
        this.viewMenu.Name = "viewMenu";
        this.viewMenu.Size = new System.Drawing.Size(44, 20);
        this.viewMenu.Text = "&View";
        this.browserWindowItem.Name = "browserWindowItem";
        this.browserWindowItem.Size = new System.Drawing.Size(180, 22);
        this.browserWindowItem.Text = "&Browser Window";
        this.browserWindowItem.Click += new System.EventHandler(this.browserWindowItem_Click);
        this.resultsMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.copyLinkItem,
            this.defaultOrderItem});
        this.defaultOrderItem.Name = "defaultOrderItem";
        this.defaultOrderItem.Size = new System.Drawing.Size(180, 22);
        this.defaultOrderItem.Text = "&Default order (new first)";
        this.defaultOrderItem.Click += new System.EventHandler(this.defaultOrderItem_Click);
        this.resultsMenu.Name = "resultsMenu";
        this.resultsMenu.Size = new System.Drawing.Size(181, 26);
        this.copyLinkItem.Name = "copyLinkItem";
        this.copyLinkItem.Size = new System.Drawing.Size(180, 22);
        this.copyLinkItem.Text = "&Copy link to listing";
        this.copyLinkItem.Click += new System.EventHandler(this.copyLinkItem_Click);
        this.siteAccessColumn.Text = "Reads via";
        this.siteAccessColumn.Width = 70;
        this.exitItem.Name = "exitItem";
        this.exitItem.Size = new System.Drawing.Size(180, 22);
        this.exitItem.Text = "E&xit";
        this.exitItem.Click += new System.EventHandler(this.exitItem_Click);
        //
        // searchMenu
        //
        this.searchMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.searchNowItem,
            this.cancelItem,
            this.topicItem});
        this.searchMenu.Name = "searchMenu";
        this.searchMenu.Size = new System.Drawing.Size(54, 20);
        this.searchMenu.Text = "&Search";
        //
        // searchNowItem
        //
        this.searchNowItem.Name = "searchNowItem";
        this.searchNowItem.ShortcutKeys = System.Windows.Forms.Keys.F5;
        this.searchNowItem.Size = new System.Drawing.Size(180, 22);
        this.searchNowItem.Text = "Search &Now";
        this.searchNowItem.Click += new System.EventHandler(this.searchNow_Click);
        //
        // cancelItem
        //
        this.cancelItem.Name = "cancelItem";
        this.cancelItem.Size = new System.Drawing.Size(180, 22);
        this.cancelItem.Text = "&Cancel Search";
        this.cancelItem.Click += new System.EventHandler(this.cancelSearch_Click);
        //
        // commandBar
        //
        this.commandBar.Controls.Add(this.searchButton);
        this.commandBar.Controls.Add(this.cancelButton);
        this.commandBar.Controls.Add(this.clearResultsButton);
        this.commandBar.Controls.Add(this.exportButton);
        this.commandBar.Controls.Add(this.skipFreshBox);
        this.commandBar.Controls.Add(this.topicButton);
        this.commandBar.Controls.Add(this.commandBarLine);
        this.commandBar.Dock = System.Windows.Forms.DockStyle.Top;
        this.commandBar.Location = new System.Drawing.Point(0, 24);
        this.commandBar.Name = "commandBar";
        this.commandBar.Size = new System.Drawing.Size(1280, 52);
        this.commandBar.TabIndex = 1;
        //
        // commandBarLine
        //
        this.commandBarLine.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.commandBarLine.Location = new System.Drawing.Point(0, 51);
        this.commandBarLine.Name = "commandBarLine";
        this.commandBarLine.Size = new System.Drawing.Size(1280, 1);
        this.commandBarLine.TabIndex = 3;
        //
        // searchButton
        //
        this.searchButton.Location = new System.Drawing.Point(10, 9);
        this.searchButton.Name = "searchButton";
        this.searchButton.Size = new System.Drawing.Size(132, 34);
        this.searchButton.TabIndex = 0;
        this.searchButton.Text = "Search Now";
        this.toolTip.SetToolTip(this.searchButton, "Search every ticked website for every ticked wanted stamp (F5)");
        this.searchButton.Click += new System.EventHandler(this.searchNow_Click);
        //
        // cancelButton
        //
        this.cancelButton.Location = new System.Drawing.Point(150, 9);
        this.cancelButton.Name = "cancelButton";
        this.cancelButton.Size = new System.Drawing.Size(100, 34);
        this.cancelButton.TabIndex = 1;
        this.cancelButton.Text = "Cancel";
        this.toolTip.SetToolTip(this.cancelButton, "Stop the running search; what it has found so far is kept");
        this.cancelButton.Click += new System.EventHandler(this.cancelSearch_Click);
        //
        // clearResultsButton
        //
        this.clearResultsButton.Location = new System.Drawing.Point(258, 9);
        this.clearResultsButton.Name = "clearResultsButton";
        this.clearResultsButton.Size = new System.Drawing.Size(132, 34);
        this.clearResultsButton.TabIndex = 2;
        this.clearResultsButton.Text = "Clear Results";
        this.toolTip.SetToolTip(this.clearResultsButton, "Remove all saved listings and empty the activity list; the next search starts fresh");
        this.clearResultsButton.Click += new System.EventHandler(this.clearResultsButton_Click);
        //
        // topicButton
        //
        this.topicButton.Location = new System.Drawing.Point(398, 9);
        this.topicButton.Name = "topicButton";
        this.topicButton.Size = new System.Drawing.Size(170, 34);
        this.topicButton.TabIndex = 4;
        this.topicButton.Text = "Suggest by Topic...";
        this.toolTip.SetToolTip(this.topicButton, "Find stamps for a topic (lighthouses, radio...) and add the ones you want to the wanted list");
        this.topicButton.Click += new System.EventHandler(this.topicItem_Click);
        //
        // exportButton
        //
        this.exportButton.Location = new System.Drawing.Point(576, 9);
        this.exportButton.Name = "exportButton";
        this.exportButton.Size = new System.Drawing.Size(150, 34);
        this.exportButton.TabIndex = 5;
        this.exportButton.Text = "Export Results...";
        this.toolTip.SetToolTip(this.exportButton, "Save the listings shown below as an Excel spreadsheet, with a link to each listing");
        this.exportButton.Click += new System.EventHandler(this.exportResults_Click);
        //
        // skipFreshBox
        //
        this.skipFreshBox.AutoSize = true;
        this.skipFreshBox.Location = new System.Drawing.Point(740, 17);
        this.skipFreshBox.Name = "skipFreshBox";
        this.skipFreshBox.TabIndex = 6;
        this.skipFreshBox.Text = "Skip stamps searched recently";
        this.toolTip.SetToolTip(this.skipFreshBox, "Ticked: Search Now leaves alone every stamp it already searched on a website a short while ago, and only does the rest. Untick to search everything again.");
        //
        // topicItem
        //
        this.topicItem.Name = "topicItem";
        this.topicItem.Size = new System.Drawing.Size(180, 22);
        this.topicItem.Text = "Suggest Stamps for a &Topic...";
        this.topicItem.Click += new System.EventHandler(this.topicItem_Click);
        //
        // resultsHeader
        //
        this.resultsHeader.Controls.Add(this.resultsCountLabel);
        this.resultsHeader.Controls.Add(this.resultsTitleLabel);
        this.resultsHeader.Controls.Add(this.resultsFindPanel);
        this.resultsHeader.Controls.Add(this.resetFiltersLink);
        this.resultsHeader.Dock = System.Windows.Forms.DockStyle.Top;
        this.resultsHeader.Location = new System.Drawing.Point(0, 0);
        this.resultsHeader.Name = "resultsHeader";
        this.resultsHeader.Padding = new System.Windows.Forms.Padding(8, 0, 10, 0);
        this.resultsHeader.Size = new System.Drawing.Size(916, 36);
        this.resultsHeader.TabIndex = 3;
        //
        // resultsTitleLabel
        //
        this.resultsTitleLabel.AutoSize = true;
        this.resultsTitleLabel.Dock = System.Windows.Forms.DockStyle.Left;
        this.resultsTitleLabel.Name = "resultsTitleLabel";
        this.resultsTitleLabel.Padding = new System.Windows.Forms.Padding(0, 8, 8, 0);
        this.resultsTitleLabel.TabIndex = 0;
        this.resultsTitleLabel.Text = "Search results";
        //
        // resultsCountLabel
        //
        this.resultsCountLabel.Dock = System.Windows.Forms.DockStyle.Fill;
        this.resultsCountLabel.Name = "resultsCountLabel";
        this.resultsCountLabel.TabIndex = 1;
        this.resultsCountLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // resultsFindPanel
        //
        this.resultsFindPanel.Controls.Add(this.resultsFindLabel);
        this.resultsFindPanel.Controls.Add(this.resultsFindBox);
        this.resultsFindPanel.Dock = System.Windows.Forms.DockStyle.Right;
        this.resultsFindPanel.Name = "resultsFindPanel";
        this.resultsFindPanel.Size = new System.Drawing.Size(270, 36);
        this.resultsFindPanel.TabIndex = 3;
        //
        // resultsFindLabel
        //
        this.resultsFindLabel.AutoSize = true;
        this.resultsFindLabel.Location = new System.Drawing.Point(0, 10);
        this.resultsFindLabel.Name = "resultsFindLabel";
        this.resultsFindLabel.TabIndex = 0;
        this.resultsFindLabel.Text = "Fi&nd:";
        //
        // resultsFindBox
        //
        this.resultsFindBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.resultsFindBox.Location = new System.Drawing.Point(40, 7);
        this.resultsFindBox.MaxLength = 100;
        this.resultsFindBox.Name = "resultsFindBox";
        this.resultsFindBox.PlaceholderText = "Search these results";
        this.resultsFindBox.Size = new System.Drawing.Size(226, 23);
        this.resultsFindBox.TabIndex = 1;
        this.toolTip.SetToolTip(this.resultsFindBox, "Show only the rows that contain what you type, in any column. Several words: every one must appear (for example 1881 rapid). Clear the box to see everything.");
        this.resultsFindBox.TextChanged += new System.EventHandler(this.resultsFindBox_TextChanged);
        //
        // resetFiltersLink
        //
        this.resetFiltersLink.Dock = System.Windows.Forms.DockStyle.Right;
        this.resetFiltersLink.Name = "resetFiltersLink";
        this.resetFiltersLink.Size = new System.Drawing.Size(110, 36);
        this.resetFiltersLink.TabIndex = 2;
        this.resetFiltersLink.TabStop = true;
        this.resetFiltersLink.Text = "Reset filters";
        this.resetFiltersLink.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        this.toolTip.SetToolTip(this.resetFiltersLink, "Put every filter below back to its starting choice");
        this.resetFiltersLink.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.resetFiltersLink_LinkClicked);
        //
        // showGroup
        //
        this.showGroup.AutoSize = true;
        this.showGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.showGroup.Controls.Add(this.showFlow);
        this.showGroup.Name = "showGroup";
        this.showGroup.Padding = new System.Windows.Forms.Padding(6, 2, 6, 2);
        this.showGroup.Size = new System.Drawing.Size(200, 48);
        this.showGroup.TabIndex = 0;
        this.showGroup.TabStop = false;
        this.showGroup.Text = "Show";
        //
        // showFlow
        //
        this.showFlow.AutoSize = true;
        this.showFlow.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.showFlow.Controls.Add(this.stampFilterBox);
        this.showFlow.Controls.Add(this.newOnlyBox);
        this.showFlow.Location = new System.Drawing.Point(6, 18);
        this.showFlow.Name = "showFlow";
        this.showFlow.Size = new System.Drawing.Size(100, 29);
        this.showFlow.TabIndex = 0;
        this.showFlow.WrapContents = false;
        //
        // stampFilterBox
        //
        this.stampFilterBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.stampFilterBox.Name = "stampFilterBox";
        this.stampFilterBox.Size = new System.Drawing.Size(130, 23);
        this.stampFilterBox.TabIndex = 0;
        this.toolTip.SetToolTip(this.stampFilterBox, "Show only the listings for one Scott number");
        this.stampFilterBox.SelectedIndexChanged += new System.EventHandler(this.stampFilterBox_SelectedIndexChanged);
        //
        // newOnlyBox
        //
        this.newOnlyBox.AutoSize = true;
        this.newOnlyBox.Margin = new System.Windows.Forms.Padding(10, 6, 3, 0);
        this.newOnlyBox.Name = "newOnlyBox";
        this.newOnlyBox.TabIndex = 1;
        this.newOnlyBox.Text = "New only";
        this.toolTip.SetToolTip(this.newOnlyBox, "Show only the listings the last search found for the first time");
        this.newOnlyBox.CheckedChanged += new System.EventHandler(this.newOnlyBox_CheckedChanged);
        //
        // logHeaderLabel
        //
        this.logHeaderLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this.logHeaderLabel.Name = "logHeaderLabel";
        this.logHeaderLabel.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
        this.logHeaderLabel.Size = new System.Drawing.Size(916, 26);
        this.logHeaderLabel.TabIndex = 1;
        this.logHeaderLabel.Text = "Activity";
        this.logHeaderLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // statusStrip
        //
        this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.statusLabel,
            this.progressBar});
        this.statusStrip.Location = new System.Drawing.Point(0, 699);
        this.statusStrip.Name = "statusStrip";
        this.statusStrip.Size = new System.Drawing.Size(1184, 22);
        this.statusStrip.TabIndex = 3;
        //
        // statusLabel
        //
        this.statusLabel.Name = "statusLabel";
        this.statusLabel.Size = new System.Drawing.Size(1067, 17);
        this.statusLabel.Spring = true;
        this.statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // progressBar
        //
        this.progressBar.Name = "progressBar";
        this.progressBar.Size = new System.Drawing.Size(100, 16);
        //
        // mainSplit
        //
        this.mainSplit.Dock = System.Windows.Forms.DockStyle.Fill;
        this.mainSplit.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
        this.mainSplit.Location = new System.Drawing.Point(0, 51);
        this.mainSplit.Name = "mainSplit";
        //
        // mainSplit.Panel1
        //
        this.mainSplit.Panel1.Controls.Add(this.leftTabs);
        this.mainSplit.Panel1MinSize = 280;
        //
        // mainSplit.Panel2
        //
        this.mainSplit.Panel2.Controls.Add(this.rightSplit);
        this.mainSplit.Size = new System.Drawing.Size(1184, 648);
        this.mainSplit.SplitterDistance = 470;
        this.mainSplit.TabIndex = 2;
        //
        // leftTabs
        //
        this.leftTabs.Controls.Add(this.wantedTab);
        this.leftTabs.Controls.Add(this.sitesTab);
        this.leftTabs.Dock = System.Windows.Forms.DockStyle.Fill;
        this.leftTabs.Location = new System.Drawing.Point(0, 0);
        this.leftTabs.Name = "leftTabs";
        this.leftTabs.SelectedIndex = 0;
        this.leftTabs.Size = new System.Drawing.Size(360, 648);
        this.leftTabs.TabIndex = 0;
        //
        // wantedTab
        //
        this.wantedTab.Controls.Add(this.wantedGrid);
        this.wantedTab.Controls.Add(this.wantedHintLabel);
        this.wantedTab.Controls.Add(this.wantedPanel);
        this.wantedTab.Controls.Add(this.listPanel);
        this.wantedTab.Location = new System.Drawing.Point(4, 24);
        this.wantedTab.Name = "wantedTab";
        this.wantedTab.Padding = new System.Windows.Forms.Padding(3);
        this.wantedTab.Size = new System.Drawing.Size(352, 620);
        this.wantedTab.TabIndex = 0;
        this.wantedTab.Text = "Wanted Stamps";
        this.wantedTab.UseVisualStyleBackColor = true;
        //
        // wantedGrid
        //
        this.wantedGrid.AllowUserToAddRows = false;
        this.wantedGrid.AllowUserToDeleteRows = false;
        this.wantedGrid.AllowUserToResizeRows = false;
        this.wantedGrid.BackgroundColor = System.Drawing.SystemColors.Window;
        this.wantedGrid.BorderStyle = System.Windows.Forms.BorderStyle.None;
        this.wantedGrid.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        this.wantedGrid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.wantedIncludeColumn,
            this.wantedCountryColumn,
            this.wantedNumberColumn,
            this.wantedListingsColumn,
            this.wantedNotesColumn});
        this.wantedGrid.Dock = System.Windows.Forms.DockStyle.Fill;
        this.wantedGrid.Location = new System.Drawing.Point(3, 27);
        this.wantedGrid.Name = "wantedGrid";
        this.wantedGrid.RowHeadersVisible = false;
        this.wantedGrid.RowTemplate.Height = 25;
        this.wantedGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
        this.wantedGrid.Size = new System.Drawing.Size(346, 488);
        this.wantedGrid.TabIndex = 0;
        this.wantedGrid.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.wantedGrid_CellContentClick);
        this.wantedGrid.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.wantedGrid_CellValueChanged);
        this.wantedGrid.CurrentCellDirtyStateChanged += new System.EventHandler(this.wantedGrid_CurrentCellDirtyStateChanged);
        this.wantedGrid.SelectionChanged += new System.EventHandler(this.wantedGrid_SelectionChanged);
        this.wantedGrid.CellPainting += new System.Windows.Forms.DataGridViewCellPaintingEventHandler(this.wantedGrid_CellPainting);
        this.wantedGrid.ColumnHeaderMouseClick += new System.Windows.Forms.DataGridViewCellMouseEventHandler(this.wantedGrid_ColumnHeaderMouseClick);
        this.wantedGrid.SortCompare += new System.Windows.Forms.DataGridViewSortCompareEventHandler(this.wantedGrid_SortCompare);
        this.wantedGrid.Sorted += new System.EventHandler(this.wantedGrid_Sorted);
        this.wantedIncludeColumn.HeaderText = "Search";
        this.wantedIncludeColumn.Name = "wantedIncludeColumn";
        this.wantedIncludeColumn.Resizable = System.Windows.Forms.DataGridViewTriState.False;
        this.wantedIncludeColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
        this.wantedIncludeColumn.ToolTipText = "Ticked stamps are included in searches. The box up here ticks or unticks the whole list.";
        this.wantedIncludeColumn.Width = 82;
        this.wantedCountryColumn.HeaderText = "Country";
        this.wantedCountryColumn.Name = "wantedCountryColumn";
        this.wantedCountryColumn.ReadOnly = true;
        this.wantedCountryColumn.Width = 62;
        this.wantedNumberColumn.HeaderText = "Scott #";
        this.wantedNumberColumn.Name = "wantedNumberColumn";
        this.wantedNumberColumn.ReadOnly = true;
        this.wantedNumberColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
        this.wantedNumberColumn.ToolTipText = "Click a number to see pictures of the stamp";
        this.wantedNumberColumn.TrackVisitedState = false;
        this.wantedNumberColumn.Width = 80;
        this.wantedListingsColumn.DefaultCellStyle = new System.Windows.Forms.DataGridViewCellStyle { Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleCenter };
        this.wantedListingsColumn.HeaderText = "Listings";
        this.wantedListingsColumn.Name = "wantedListingsColumn";
        this.wantedListingsColumn.ReadOnly = true;
        this.wantedListingsColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
        this.wantedListingsColumn.ToolTipText = "How many listings the last searches found for the stamp. NA = every enabled website was searched and none has it. Blank = not searched yet. Click to sort by scarcity.";
        this.wantedListingsColumn.Width = 66;
        this.wantedNotesColumn.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
        this.wantedNotesColumn.HeaderText = "Notes";
        this.wantedNotesColumn.Name = "wantedNotesColumn";
        this.wantedNotesColumn.ReadOnly = true;
        this.wantedHintLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this.wantedHintLabel.Location = new System.Drawing.Point(3, 3);
        this.wantedHintLabel.Name = "wantedHintLabel";
        this.wantedHintLabel.Size = new System.Drawing.Size(346, 24);
        this.wantedHintLabel.TabIndex = 2;
        this.wantedHintLabel.Text = "Tick the stamps to search for. Select one to edit it below.";
        this.wantedHintLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // listPanel
        //
        this.listPanel.Controls.Add(this.listLabel);
        this.listPanel.Controls.Add(this.countryFilterLabel);
        this.listPanel.Controls.Add(this.countryFilterBox);
        this.listPanel.Controls.Add(this.listBox);
        this.listPanel.Controls.Add(this.importListLink);
        this.listPanel.Controls.Add(this.removeListLink);
        this.listPanel.Controls.Add(this.wantedFindLabel);
        this.listPanel.Controls.Add(this.wantedFindBox);
        this.listPanel.Controls.Add(this.catalogTopicLink);
        this.listPanel.Controls.Add(this.updateListLink);
        this.listPanel.Dock = System.Windows.Forms.DockStyle.Top;
        this.listPanel.Location = new System.Drawing.Point(3, 3);
        this.listPanel.Name = "listPanel";
        this.listPanel.Size = new System.Drawing.Size(316, 140);
        this.listPanel.TabIndex = 3;
        //
        // listLabel
        //
        this.listLabel.AutoSize = true;
        this.listLabel.Location = new System.Drawing.Point(4, 9);
        this.listLabel.Name = "listLabel";
        this.listLabel.TabIndex = 0;
        this.listLabel.Text = "&List:";
        //
        // listBox
        //
        this.listBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.listBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.listBox.DropDownWidth = 420;
        this.listBox.Location = new System.Drawing.Point(38, 5);
        this.listBox.Name = "listBox";
        this.listBox.Size = new System.Drawing.Size(274, 23);
        this.listBox.TabIndex = 1;
        this.toolTip.SetToolTip(this.listBox, "The wanted list in use. Searches and results use this list only.");
        this.listBox.SelectedIndexChanged += new System.EventHandler(this.listBox_SelectedIndexChanged);
        //
        // countryFilterLabel
        //
        this.countryFilterLabel.AutoSize = true;
        this.countryFilterLabel.Location = new System.Drawing.Point(4, 39);
        this.countryFilterLabel.Name = "countryFilterLabel";
        this.countryFilterLabel.TabIndex = 6;
        this.countryFilterLabel.Text = "Countr&y:";
        //
        // countryFilterBox
        //
        this.countryFilterBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.countryFilterBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.countryFilterBox.Location = new System.Drawing.Point(62, 35);
        this.countryFilterBox.MaxDropDownItems = 24;
        this.countryFilterBox.Name = "countryFilterBox";
        this.countryFilterBox.Size = new System.Drawing.Size(250, 23);
        this.countryFilterBox.TabIndex = 7;
        this.toolTip.SetToolTip(this.countryFilterBox, "Show only this country's stamps. Ticked stamps of other countries are still searched.");
        this.countryFilterBox.SelectedIndexChanged += new System.EventHandler(this.countryFilterBox_SelectedIndexChanged);
        //
        // wantedFindLabel
        //
        this.wantedFindLabel.AutoSize = true;
        this.wantedFindLabel.Location = new System.Drawing.Point(4, 69);
        this.wantedFindLabel.Name = "wantedFindLabel";
        this.wantedFindLabel.TabIndex = 10;
        this.wantedFindLabel.Text = "&Find:";
        //
        // wantedFindBox
        //
        this.wantedFindBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.wantedFindBox.Location = new System.Drawing.Point(62, 65);
        this.wantedFindBox.MaxLength = 100;
        this.wantedFindBox.Name = "wantedFindBox";
        this.wantedFindBox.PlaceholderText = "Search this list";
        this.wantedFindBox.Size = new System.Drawing.Size(250, 23);
        this.wantedFindBox.TabIndex = 11;
        this.toolTip.SetToolTip(this.wantedFindBox, "Show only the rows that contain what you type, in any column. Several words: every one must appear (for example 1881 rapid). Clear the box to see everything. The tick box in the Search heading then ticks only the rows on show.");
        this.wantedFindBox.TextChanged += new System.EventHandler(this.wantedFindBox_TextChanged);
        //
        // importListLink
        //
        this.importListLink.AutoSize = true;
        this.importListLink.Location = new System.Drawing.Point(4, 96);
        this.importListLink.Name = "importListLink";
        this.importListLink.TabIndex = 4;
        this.importListLink.TabStop = true;
        this.importListLink.Text = "Import checklist...";
        this.toolTip.SetToolTip(this.importListLink, "Make a new wanted list from an ATA checklist spreadsheet (.xlsx) you have");
        this.importListLink.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.importChecklist_Click);
        //
        // removeListLink
        //
        this.removeListLink.AutoSize = true;
        this.removeListLink.Location = new System.Drawing.Point(124, 96);
        this.removeListLink.Name = "removeListLink";
        this.removeListLink.TabIndex = 5;
        this.removeListLink.TabStop = true;
        this.removeListLink.Text = "Remove list";
        this.toolTip.SetToolTip(this.removeListLink, "Remove this checklist from StampFinder (your spreadsheet is not touched)");
        this.removeListLink.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.removeListLink_LinkClicked);
        //
        // catalogTopicLink
        //
        this.catalogTopicLink.AutoSize = true;
        this.catalogTopicLink.Location = new System.Drawing.Point(4, 118);
        this.catalogTopicLink.Name = "catalogTopicLink";
        this.catalogTopicLink.TabIndex = 8;
        this.catalogTopicLink.TabStop = true;
        this.catalogTopicLink.Text = "Mystic topic...";
        this.toolTip.SetToolTip(this.catalogTopicLink, "Start a list of your own from a topic of the Mystic catalogue (Telegraph, Space, Birds...); add numbers from other websites to it afterwards");
        this.catalogTopicLink.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.catalogTopic_Click);
        //
        // updateListLink
        //
        this.updateListLink.AutoSize = true;
        this.updateListLink.Location = new System.Drawing.Point(124, 118);
        this.updateListLink.Name = "updateListLink";
        this.updateListLink.TabIndex = 9;
        this.updateListLink.TabStop = true;
        this.updateListLink.Text = "Update from Mystic";
        this.updateListLink.Visible = false;
        this.toolTip.SetToolTip(this.updateListLink, "Read this topic from the Mystic catalogue again: numbers the list does not have yet are added; nothing is changed or removed");
        this.updateListLink.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.updateListLink_LinkClicked);
        //
        // copyToCustomButton
        //
        this.copyToCustomButton.Location = new System.Drawing.Point(4, 66);
        this.copyToCustomButton.Name = "copyToCustomButton";
        this.copyToCustomButton.Size = new System.Drawing.Size(230, 30);
        this.copyToCustomButton.TabIndex = 9;
        this.copyToCustomButton.Text = "&Copy Selected to Custom List";
        this.copyToCustomButton.Visible = false;
        this.copyToCustomButton.Click += new System.EventHandler(this.copyToCustomButton_Click);
        //
        // checklistHintLabel
        //
        this.checklistHintLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.checklistHintLabel.Location = new System.Drawing.Point(4, 8);
        this.checklistHintLabel.Name = "checklistHintLabel";
        this.checklistHintLabel.Size = new System.Drawing.Size(308, 54);
        this.checklistHintLabel.TabIndex = 10;
        this.checklistHintLabel.Text = "Green rows are already on your custom list. To add others, select them (Ctrl or Shift for several) and copy.";
        this.checklistHintLabel.Visible = false;
        //
        // wantedPanel
        //
        this.wantedPanel.Controls.Add(this.countryLabel);
        this.wantedPanel.Controls.Add(this.countryBox);
        this.wantedPanel.Controls.Add(this.numberLabel);
        this.wantedPanel.Controls.Add(this.numberBox);
        this.wantedPanel.Controls.Add(this.notesLabel);
        this.wantedPanel.Controls.Add(this.notesBox);
        this.wantedPanel.Controls.Add(this.addWantedButton);
        this.wantedPanel.Controls.Add(this.updateWantedButton);
        this.wantedPanel.Controls.Add(this.removeWantedButton);
        this.wantedPanel.Controls.Add(this.copyToCustomButton);
        this.wantedPanel.Controls.Add(this.checklistHintLabel);
        this.wantedPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.wantedPanel.Location = new System.Drawing.Point(3, 515);
        this.wantedPanel.Name = "wantedPanel";
        this.wantedPanel.Size = new System.Drawing.Size(346, 102);
        this.wantedPanel.TabIndex = 1;
        //
        // countryLabel
        //
        this.countryLabel.AutoSize = true;
        this.countryLabel.Location = new System.Drawing.Point(4, 12);
        this.countryLabel.Name = "countryLabel";
        this.countryLabel.Size = new System.Drawing.Size(53, 15);
        this.countryLabel.TabIndex = 0;
        this.countryLabel.Text = "Country:";
        //
        // countryBox
        //
        this.countryBox.Location = new System.Drawing.Point(64, 9);
        this.countryBox.MaxLength = 40;
        this.countryBox.Name = "countryBox";
        this.countryBox.Size = new System.Drawing.Size(64, 23);
        this.countryBox.TabIndex = 1;
        //
        // numberLabel
        //
        this.numberLabel.AutoSize = true;
        this.numberLabel.Location = new System.Drawing.Point(138, 12);
        this.numberLabel.Name = "numberLabel";
        this.numberLabel.Size = new System.Drawing.Size(47, 15);
        this.numberLabel.TabIndex = 2;
        this.numberLabel.Text = "Scott #:";
        //
        // numberBox
        //
        this.numberBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.numberBox.Location = new System.Drawing.Point(192, 9);
        this.numberBox.MaxLength = 15;
        this.numberBox.Name = "numberBox";
        this.numberBox.Size = new System.Drawing.Size(150, 23);
        this.numberBox.TabIndex = 3;
        this.numberBox.KeyDown += new System.Windows.Forms.KeyEventHandler(this.numberBox_KeyDown);
        //
        // notesLabel
        //
        this.notesLabel.AutoSize = true;
        this.notesLabel.Location = new System.Drawing.Point(4, 42);
        this.notesLabel.Name = "notesLabel";
        this.notesLabel.Size = new System.Drawing.Size(41, 15);
        this.notesLabel.TabIndex = 4;
        this.notesLabel.Text = "Notes:";
        //
        // notesBox
        //
        this.notesBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.notesBox.Location = new System.Drawing.Point(64, 39);
        this.notesBox.MaxLength = 200;
        this.notesBox.Name = "notesBox";
        this.notesBox.Size = new System.Drawing.Size(278, 23);
        this.notesBox.TabIndex = 5;
        //
        // addWantedButton
        //
        this.addWantedButton.Location = new System.Drawing.Point(4, 70);
        this.addWantedButton.Name = "addWantedButton";
        this.addWantedButton.Size = new System.Drawing.Size(84, 26);
        this.addWantedButton.TabIndex = 6;
        this.addWantedButton.Text = "&Add New";
        this.updateWantedButton.Location = new System.Drawing.Point(94, 70);
        this.updateWantedButton.Name = "updateWantedButton";
        this.updateWantedButton.Size = new System.Drawing.Size(106, 26);
        this.updateWantedButton.TabIndex = 8;
        this.updateWantedButton.Text = "Save &Changes";
        this.updateWantedButton.UseVisualStyleBackColor = true;
        this.updateWantedButton.Click += new System.EventHandler(this.updateWantedButton_Click);
        this.addWantedButton.UseVisualStyleBackColor = true;
        this.addWantedButton.Click += new System.EventHandler(this.addWantedButton_Click);
        //
        // removeWantedButton
        //
        this.removeWantedButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.removeWantedButton.Location = new System.Drawing.Point(226, 70);
        this.removeWantedButton.Name = "removeWantedButton";
        this.removeWantedButton.Size = new System.Drawing.Size(116, 26);
        this.removeWantedButton.TabIndex = 7;
        this.removeWantedButton.Text = "&Remove Selected";
        this.removeWantedButton.UseVisualStyleBackColor = true;
        this.removeWantedButton.Click += new System.EventHandler(this.removeWantedButton_Click);
        //
        // sitesTab
        //
        this.sitesTab.Controls.Add(this.sitesList);
        this.sitesTab.Controls.Add(this.sitesHintLabel);
        this.sitesTab.Controls.Add(this.sitesPanel);
        this.sitesTab.Location = new System.Drawing.Point(4, 24);
        this.sitesTab.Name = "sitesTab";
        this.sitesTab.Padding = new System.Windows.Forms.Padding(3);
        this.sitesTab.Size = new System.Drawing.Size(352, 620);
        this.sitesTab.TabIndex = 1;
        this.sitesTab.Text = "Websites";
        this.sitesTab.UseVisualStyleBackColor = true;
        //
        // sitesList
        //
        this.sitesList.CheckBoxes = true;
        this.sitesList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.siteNameColumn,
            this.siteAccessColumn,
            this.siteStatusColumn});
        this.sitesList.Dock = System.Windows.Forms.DockStyle.Fill;
        this.sitesList.FullRowSelect = true;
        this.sitesList.HideSelection = false;
        this.sitesList.Location = new System.Drawing.Point(3, 27);
        this.sitesList.MultiSelect = false;
        this.sitesList.Name = "sitesList";
        this.sitesList.ShowItemToolTips = true;
        this.sitesList.Size = new System.Drawing.Size(346, 548);
        this.sitesList.TabIndex = 0;
        this.sitesList.UseCompatibleStateImageBehavior = false;
        this.sitesList.View = System.Windows.Forms.View.Details;
        this.sitesList.ItemCheck += new System.Windows.Forms.ItemCheckEventHandler(this.sitesList_ItemCheck);
        this.sitesList.DoubleClick += new System.EventHandler(this.sitesList_DoubleClick);
        //
        // siteNameColumn
        //
        this.siteNameColumn.Text = "Website (ticked = searched)";
        this.siteNameColumn.Width = 170;
        //
        // siteStatusColumn
        //
        this.siteStatusColumn.Text = "Last search";
        this.siteStatusColumn.Width = 400;
        //
        // sitesHintLabel
        //
        this.sitesHintLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this.sitesHintLabel.Location = new System.Drawing.Point(3, 3);
        this.sitesHintLabel.Name = "sitesHintLabel";
        this.sitesHintLabel.Size = new System.Drawing.Size(346, 24);
        this.sitesHintLabel.TabIndex = 2;
        this.sitesHintLabel.Text = "Add a website by name; StampFinder researches it for you.";
        this.sitesHintLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // sitesPanel
        //
        this.sitesPanel.Controls.Add(this.addSiteButton);
        this.sitesPanel.Controls.Add(this.editSiteButton);
        this.sitesPanel.Controls.Add(this.removeSiteButton);
        this.sitesPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.sitesPanel.Location = new System.Drawing.Point(3, 575);
        this.sitesPanel.Name = "sitesPanel";
        this.sitesPanel.Size = new System.Drawing.Size(346, 42);
        this.sitesPanel.TabIndex = 1;
        //
        // addSiteButton
        //
        this.addSiteButton.Location = new System.Drawing.Point(4, 8);
        this.addSiteButton.Name = "addSiteButton";
        this.addSiteButton.Size = new System.Drawing.Size(90, 26);
        this.addSiteButton.TabIndex = 0;
        this.addSiteButton.Text = "&Add...";
        this.addSiteButton.UseVisualStyleBackColor = true;
        this.addSiteButton.Click += new System.EventHandler(this.addSiteButton_Click);
        //
        // editSiteButton
        //
        this.editSiteButton.Location = new System.Drawing.Point(100, 8);
        this.editSiteButton.Name = "editSiteButton";
        this.editSiteButton.Size = new System.Drawing.Size(90, 26);
        this.editSiteButton.TabIndex = 1;
        this.editSiteButton.Text = "&Edit...";
        this.editSiteButton.UseVisualStyleBackColor = true;
        this.editSiteButton.Click += new System.EventHandler(this.editSiteButton_Click);
        //
        // removeSiteButton
        //
        this.removeSiteButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.removeSiteButton.Location = new System.Drawing.Point(252, 8);
        this.removeSiteButton.Name = "removeSiteButton";
        this.removeSiteButton.Size = new System.Drawing.Size(90, 26);
        this.removeSiteButton.TabIndex = 2;
        this.removeSiteButton.Text = "&Remove";
        this.removeSiteButton.UseVisualStyleBackColor = true;
        this.removeSiteButton.Click += new System.EventHandler(this.removeSiteButton_Click);
        //
        // rightSplit
        //
        this.rightSplit.Dock = System.Windows.Forms.DockStyle.Fill;
        this.rightSplit.FixedPanel = System.Windows.Forms.FixedPanel.Panel2;
        this.rightSplit.Location = new System.Drawing.Point(0, 0);
        this.rightSplit.Name = "rightSplit";
        this.rightSplit.Orientation = System.Windows.Forms.Orientation.Horizontal;
        //
        // rightSplit.Panel1
        //
        this.rightSplit.Panel1.Controls.Add(this.resultsGrid);
        this.rightSplit.Panel1.Controls.Add(this.emptyLabel);
        this.rightSplit.Panel1.Controls.Add(this.filterPanel);
        this.rightSplit.Panel1.Controls.Add(this.resultsHeader);
        //
        // rightSplit.Panel2
        //
        this.rightSplit.Panel2.Controls.Add(this.logBox);
        this.rightSplit.Panel2.Controls.Add(this.logHeaderLabel);
        this.rightSplit.Size = new System.Drawing.Size(916, 662);
        this.rightSplit.SplitterDistance = 520;
        this.rightSplit.TabIndex = 0;
        //
        // resultsGrid
        //
        this.resultsGrid.AllowUserToAddRows = false;
        this.resultsGrid.AllowUserToDeleteRows = false;
        this.resultsGrid.AllowUserToResizeRows = false;
        this.resultsGrid.BackgroundColor = System.Drawing.SystemColors.Window;
        this.resultsGrid.BorderStyle = System.Windows.Forms.BorderStyle.None;
        this.resultsGrid.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        this.resultsGrid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.newColumn,
            this.idColumn,
            this.stampColumn,
            this.siteColumn,
            this.sellerColumn,
            this.conditionColumn,
            this.typeColumn,
            this.titleColumn,
            this.priceColumn,
            this.quantityColumn,
            this.eachColumn,
            this.listedColumn,
            this.firstSeenColumn,
            this.urlColumn});
        this.resultsGrid.Dock = System.Windows.Forms.DockStyle.Fill;
        this.resultsGrid.Location = new System.Drawing.Point(0, 0);
        this.resultsGrid.MultiSelect = false;
        this.resultsGrid.Name = "resultsGrid";
        this.resultsGrid.ReadOnly = true;
        this.resultsGrid.RowHeadersVisible = false;
        this.resultsGrid.RowTemplate.Height = 25;
        this.resultsGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
        this.resultsGrid.ShowCellToolTips = true;
        this.resultsGrid.Size = new System.Drawing.Size(820, 490);
        this.resultsGrid.TabIndex = 0;
        this.resultsGrid.ContextMenuStrip = this.resultsMenu;
        this.resultsGrid.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.resultsGrid_CellContentClick);
        this.resultsGrid.CellMouseDown += new System.Windows.Forms.DataGridViewCellMouseEventHandler(this.resultsGrid_CellMouseDown);
        this.resultsGrid.SortCompare += new System.Windows.Forms.DataGridViewSortCompareEventHandler(this.resultsGrid_SortCompare);
        this.resultsGrid.Sorted += new System.EventHandler(this.resultsGrid_Sorted);
        this.resultsGrid.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.resultsGrid_CellDoubleClick);
        //
        // newColumn
        //
        this.newColumn.HeaderText = "";
        this.newColumn.Name = "newColumn";
        this.newColumn.ReadOnly = true;
        this.newColumn.Width = 48;
        //
        // idColumn
        //
        this.idColumn.HeaderText = "ID";
        this.idColumn.Name = "idColumn";
        this.idColumn.ReadOnly = true;
        this.idColumn.ToolTipText = "StampFinder's own number for the listing";
        this.idColumn.Width = 50;
        //
        // stampColumn
        //
        this.stampColumn.HeaderText = "Stamp";
        this.stampColumn.Name = "stampColumn";
        this.stampColumn.ReadOnly = true;
        this.stampColumn.Width = 80;
        //
        // siteColumn
        //
        this.siteColumn.HeaderText = "Website";
        this.siteColumn.Name = "siteColumn";
        this.siteColumn.ReadOnly = true;
        this.siteColumn.Width = 95;
        //
        // sellerColumn
        //
        this.sellerColumn.HeaderText = "Seller";
        this.sellerColumn.Name = "sellerColumn";
        this.sellerColumn.ReadOnly = true;
        this.sellerColumn.Width = 105;
        //
        // conditionColumn
        //
        this.conditionColumn.HeaderText = "Condition";
        this.conditionColumn.Name = "conditionColumn";
        this.conditionColumn.ReadOnly = true;
        this.conditionColumn.Width = 90;
        //
        // typeColumn
        //
        this.typeColumn.HeaderText = "Type";
        this.typeColumn.Name = "typeColumn";
        this.typeColumn.ReadOnly = true;
        this.typeColumn.Width = 105;
        //
        // filterPanel
        //
        this.filterPanel.AutoSize = true;
        this.filterPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.filterPanel.Controls.Add(this.showGroup);
        this.filterPanel.Controls.Add(this.conditionGroup);
        this.filterPanel.Controls.Add(this.websiteGroup);
        this.filterPanel.Controls.Add(this.listedGroup);
        this.filterPanel.Controls.Add(this.typeGroup);
        this.filterPanel.Dock = System.Windows.Forms.DockStyle.Top;
        this.filterPanel.Location = new System.Drawing.Point(0, 0);
        this.filterPanel.Name = "filterPanel";
        this.filterPanel.Padding = new System.Windows.Forms.Padding(4, 0, 4, 6);
        this.filterPanel.Size = new System.Drawing.Size(820, 56);
        this.filterPanel.WrapContents = true;
        this.filterPanel.TabIndex = 2;
        //
        // conditionGroup
        //
        this.conditionGroup.AutoSize = true;
        this.conditionGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.conditionGroup.Controls.Add(this.conditionFlow);
        this.conditionGroup.Location = new System.Drawing.Point(5, 3);
        this.conditionGroup.Name = "conditionGroup";
        this.conditionGroup.Padding = new System.Windows.Forms.Padding(6, 2, 6, 2);
        this.conditionGroup.Size = new System.Drawing.Size(200, 48);
        this.conditionGroup.TabIndex = 0;
        this.conditionGroup.TabStop = false;
        this.conditionGroup.Text = "Condition";
        //
        // conditionFlow
        //
        this.conditionFlow.AutoSize = true;
        this.conditionFlow.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.conditionFlow.Location = new System.Drawing.Point(6, 18);
        this.conditionFlow.MinimumSize = new System.Drawing.Size(0, 29);
        this.conditionFlow.Name = "conditionFlow";
        this.conditionFlow.Size = new System.Drawing.Size(100, 25);
        this.conditionFlow.TabIndex = 0;
        this.conditionFlow.WrapContents = false;
        //
        // typeGroup
        //
        this.typeGroup.AutoSize = true;
        this.typeGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.typeGroup.Controls.Add(this.typeFlow);
        this.typeGroup.Location = new System.Drawing.Point(211, 3);
        this.typeGroup.Name = "typeGroup";
        this.typeGroup.Padding = new System.Windows.Forms.Padding(6, 2, 6, 2);
        this.typeGroup.Size = new System.Drawing.Size(200, 48);
        this.typeGroup.TabIndex = 1;
        this.typeGroup.TabStop = false;
        this.typeGroup.Text = "Type";
        //
        // typeFlow
        //
        this.typeFlow.AutoSize = true;
        this.typeFlow.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.typeFlow.Location = new System.Drawing.Point(6, 18);
        this.typeFlow.MinimumSize = new System.Drawing.Size(0, 29);
        this.typeFlow.Name = "typeFlow";
        this.typeFlow.Size = new System.Drawing.Size(100, 25);
        this.typeFlow.TabIndex = 0;
        this.typeFlow.WrapContents = false;
        //
        // websiteGroup
        //
        this.websiteGroup.AutoSize = true;
        this.websiteGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.websiteGroup.Controls.Add(this.websiteFlow);
        this.websiteGroup.Location = new System.Drawing.Point(417, 3);
        this.websiteGroup.Name = "websiteGroup";
        this.websiteGroup.Padding = new System.Windows.Forms.Padding(6, 2, 6, 2);
        this.websiteGroup.Size = new System.Drawing.Size(200, 48);
        this.websiteGroup.TabIndex = 2;
        this.websiteGroup.TabStop = false;
        this.websiteGroup.Text = "Website";
        //
        // websiteFlow
        //
        this.websiteFlow.AutoSize = true;
        this.websiteFlow.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.websiteFlow.Location = new System.Drawing.Point(6, 18);
        this.websiteFlow.MinimumSize = new System.Drawing.Size(0, 29);
        this.websiteFlow.Name = "websiteFlow";
        this.websiteFlow.Size = new System.Drawing.Size(100, 25);
        this.websiteFlow.TabIndex = 0;
        this.websiteFlow.WrapContents = false;
        //
        // listedGroup
        //
        this.listedGroup.AutoSize = true;
        this.listedGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.listedGroup.Controls.Add(this.listedFlow);
        this.listedGroup.Location = new System.Drawing.Point(623, 3);
        this.listedGroup.Name = "listedGroup";
        this.listedGroup.Padding = new System.Windows.Forms.Padding(6, 2, 6, 2);
        this.listedGroup.Size = new System.Drawing.Size(200, 48);
        this.listedGroup.TabIndex = 3;
        this.listedGroup.TabStop = false;
        this.listedGroup.Text = "Listed";
        //
        // listedFlow
        //
        this.listedFlow.AutoSize = true;
        this.listedFlow.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.listedFlow.Controls.Add(this.listedBox);
        this.listedFlow.Controls.Add(this.listedFromPicker);
        this.listedFlow.Controls.Add(this.listedToLabel);
        this.listedFlow.Controls.Add(this.listedToPicker);
        this.listedFlow.Location = new System.Drawing.Point(6, 18);
        this.listedFlow.Name = "listedFlow";
        this.listedFlow.Size = new System.Drawing.Size(100, 29);
        this.listedFlow.TabIndex = 0;
        this.listedFlow.WrapContents = false;
        //
        // listedBox
        //
        this.listedBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.listedBox.Location = new System.Drawing.Point(3, 3);
        this.listedBox.Name = "listedBox";
        this.listedBox.Size = new System.Drawing.Size(130, 23);
        this.listedBox.TabIndex = 0;
        this.listedBox.SelectedIndexChanged += new System.EventHandler(this.listedFilter_Changed);
        //
        // listedFromPicker
        //
        this.listedFromPicker.Format = System.Windows.Forms.DateTimePickerFormat.Short;
        this.listedFromPicker.Location = new System.Drawing.Point(159, 3);
        this.listedFromPicker.Name = "listedFromPicker";
        this.listedFromPicker.Size = new System.Drawing.Size(100, 23);
        this.listedFromPicker.TabIndex = 1;
        this.listedFromPicker.Visible = false;
        this.listedFromPicker.ValueChanged += new System.EventHandler(this.listedFilter_Changed);
        //
        // listedToLabel
        //
        this.listedToLabel.AutoSize = true;
        this.listedToLabel.Location = new System.Drawing.Point(265, 7);
        this.listedToLabel.Margin = new System.Windows.Forms.Padding(3, 7, 3, 0);
        this.listedToLabel.Name = "listedToLabel";
        this.listedToLabel.Size = new System.Drawing.Size(18, 15);
        this.listedToLabel.TabIndex = 2;
        this.listedToLabel.Text = "to";
        this.listedToLabel.Visible = false;
        //
        // listedToPicker
        //
        this.listedToPicker.Format = System.Windows.Forms.DateTimePickerFormat.Short;
        this.listedToPicker.Location = new System.Drawing.Point(289, 3);
        this.listedToPicker.Name = "listedToPicker";
        this.listedToPicker.Size = new System.Drawing.Size(100, 23);
        this.listedToPicker.TabIndex = 3;
        this.listedToPicker.Visible = false;
        this.listedToPicker.ValueChanged += new System.EventHandler(this.listedFilter_Changed);
        //
        // titleColumn
        //
        this.titleColumn.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
        this.titleColumn.MinimumWidth = 180;
        this.titleColumn.HeaderText = "Listing";
        this.titleColumn.Name = "titleColumn";
        this.titleColumn.ReadOnly = true;
        //
        // priceColumn
        //
        this.priceColumn.HeaderText = "Price";
        this.priceColumn.Name = "priceColumn";
        this.priceColumn.ReadOnly = true;
        this.priceColumn.Width = 80;
        //
        // quantityColumn
        //
        this.quantityColumn.HeaderText = "Qty";
        this.quantityColumn.Name = "quantityColumn";
        this.quantityColumn.ReadOnly = true;
        this.quantityColumn.ToolTipText = "How many copies of the stamp the listing says it offers; blank unless its type is Quantity";
        this.quantityColumn.Width = 45;
        //
        // eachColumn
        //
        this.eachColumn.HeaderText = "Each";
        this.eachColumn.Name = "eachColumn";
        this.eachColumn.ReadOnly = true;
        this.eachColumn.ToolTipText = "The price divided by the quantity (postage not included)";
        this.eachColumn.Width = 70;
        //
        // firstSeenColumn
        //
        this.firstSeenColumn.HeaderText = "First seen";
        this.firstSeenColumn.Name = "firstSeenColumn";
        this.firstSeenColumn.ReadOnly = true;
        this.firstSeenColumn.Width = 110;
        //
        // listedColumn
        //
        this.listedColumn.HeaderText = "Listed";
        this.listedColumn.Name = "listedColumn";
        this.listedColumn.ReadOnly = true;
        this.listedColumn.ToolTipText = "The day the website says the item was listed; blank when it does not say";
        this.listedColumn.Width = 80;
        //
        // urlColumn
        //
        this.urlColumn.HeaderText = "Listing page";
        this.urlColumn.ToolTipText = "Click to open the listing on its website";
        this.urlColumn.Width = 95;
        this.urlColumn.TrackVisitedState = false;
        this.urlColumn.Name = "urlColumn";
        this.urlColumn.ReadOnly = true;
        //
        // emptyLabel
        //
        this.emptyLabel.Dock = System.Windows.Forms.DockStyle.Fill;
        this.emptyLabel.Font = new System.Drawing.Font("Segoe UI", 12F);
        this.emptyLabel.ForeColor = System.Drawing.SystemColors.GrayText;
        this.emptyLabel.Location = new System.Drawing.Point(0, 0);
        this.emptyLabel.Name = "emptyLabel";
        this.emptyLabel.Size = new System.Drawing.Size(820, 490);
        this.emptyLabel.TabIndex = 1;
        this.emptyLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
        //
        // logBox
        //
        this.logBox.BackColor = System.Drawing.SystemColors.Window;
        this.logBox.Dock = System.Windows.Forms.DockStyle.Fill;
        this.logBox.Location = new System.Drawing.Point(0, 0);
        this.logBox.Multiline = true;
        this.logBox.Name = "logBox";
        this.logBox.ReadOnly = true;
        this.logBox.BorderStyle = System.Windows.Forms.BorderStyle.None;
        this.logBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
        this.logBox.Size = new System.Drawing.Size(820, 154);
        this.logBox.TabIndex = 0;
        //
        // MainForm
        //
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(1500, 850);
        this.Controls.Add(this.mainSplit);
        this.Controls.Add(this.commandBar);
        this.Controls.Add(this.menuStrip);
        this.Controls.Add(this.statusStrip);
        this.MainMenuStrip = this.menuStrip;
        this.MinimumSize = new System.Drawing.Size(900, 520);
        this.Name = "MainForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "StampFinder";
        this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
        this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.MainForm_FormClosed);
        this.Shown += new System.EventHandler(this.MainForm_Shown);
        this.menuStrip.ResumeLayout(false);
        this.menuStrip.PerformLayout();
        this.commandBar.ResumeLayout(false);
        this.statusStrip.ResumeLayout(false);
        this.statusStrip.PerformLayout();
        this.mainSplit.Panel1.ResumeLayout(false);
        this.mainSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this.mainSplit)).EndInit();
        this.mainSplit.ResumeLayout(false);
        this.leftTabs.ResumeLayout(false);
        this.wantedTab.ResumeLayout(false);
        this.listPanel.ResumeLayout(false);
        this.listPanel.PerformLayout();
        this.wantedPanel.ResumeLayout(false);
        this.wantedPanel.PerformLayout();
        this.sitesTab.ResumeLayout(false);
        this.sitesPanel.ResumeLayout(false);
        this.rightSplit.Panel1.ResumeLayout(false);
        this.rightSplit.Panel2.ResumeLayout(false);
        this.rightSplit.Panel2.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this.rightSplit)).EndInit();
        this.rightSplit.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this.resultsGrid)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.wantedGrid)).EndInit();
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    #endregion

    private System.Windows.Forms.MenuStrip menuStrip;
    private System.Windows.Forms.ToolStripMenuItem fileMenu;
    private System.Windows.Forms.ToolStripMenuItem openDataFolderItem;
    private System.Windows.Forms.ToolStripMenuItem exitItem;
    private System.Windows.Forms.ToolStripMenuItem searchMenu;
    private System.Windows.Forms.ToolStripMenuItem searchNowItem;
    private System.Windows.Forms.CheckBox skipFreshBox;
    private System.Windows.Forms.ToolStripMenuItem cancelItem;
    private System.Windows.Forms.ToolTip toolTip;
    private System.Windows.Forms.Panel commandBar;
    private System.Windows.Forms.Panel commandBarLine;
    private System.Windows.Forms.Button searchButton;
    private System.Windows.Forms.Button cancelButton;
    private System.Windows.Forms.Button clearResultsButton;
    private System.Windows.Forms.Button exportButton;
    private System.Windows.Forms.ToolStripMenuItem exportItem;
    private System.Windows.Forms.Button topicButton;
    private System.Windows.Forms.ToolStripMenuItem topicItem;
    private System.Windows.Forms.ToolStripMenuItem importChecklistItem;
    private System.Windows.Forms.Panel listPanel;
    private System.Windows.Forms.Label listLabel;
    private System.Windows.Forms.ComboBox listBox;
    private System.Windows.Forms.LinkLabel importListLink;
    private System.Windows.Forms.LinkLabel removeListLink;
    private System.Windows.Forms.ToolStripMenuItem catalogTopicItem;
    private System.Windows.Forms.LinkLabel catalogTopicLink;
    private System.Windows.Forms.LinkLabel updateListLink;
    private System.Windows.Forms.Button copyToCustomButton;
    private System.Windows.Forms.Label checklistHintLabel;
    private System.Windows.Forms.Panel resultsHeader;
    private System.Windows.Forms.Label resultsTitleLabel;
    private System.Windows.Forms.Label resultsCountLabel;
    private System.Windows.Forms.LinkLabel resetFiltersLink;
    private System.Windows.Forms.Panel resultsFindPanel;
    private System.Windows.Forms.Label resultsFindLabel;
    private System.Windows.Forms.TextBox resultsFindBox;
    private System.Windows.Forms.Label wantedFindLabel;
    private System.Windows.Forms.TextBox wantedFindBox;
    private System.Windows.Forms.GroupBox showGroup;
    private System.Windows.Forms.FlowLayoutPanel showFlow;
    private System.Windows.Forms.ComboBox stampFilterBox;
    private System.Windows.Forms.CheckBox newOnlyBox;
    private System.Windows.Forms.Label logHeaderLabel;
    private System.Windows.Forms.ToolStripMenuItem defaultOrderItem;
    private System.Windows.Forms.StatusStrip statusStrip;
    private System.Windows.Forms.ToolStripStatusLabel statusLabel;
    private System.Windows.Forms.ToolStripProgressBar progressBar;
    private System.Windows.Forms.SplitContainer mainSplit;
    private System.Windows.Forms.TabControl leftTabs;
    private System.Windows.Forms.TabPage wantedTab;
    private System.Windows.Forms.DataGridView wantedGrid;
    private System.Windows.Forms.DataGridViewCheckBoxColumn wantedIncludeColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn wantedCountryColumn;
    private System.Windows.Forms.DataGridViewLinkColumn wantedNumberColumn;
    private System.Windows.Forms.Label countryFilterLabel;
    private System.Windows.Forms.ComboBox countryFilterBox;
    private System.Windows.Forms.DataGridViewTextBoxColumn wantedListingsColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn wantedNotesColumn;
    private System.Windows.Forms.Label wantedHintLabel;
    private System.Windows.Forms.Button updateWantedButton;
    private System.Windows.Forms.Panel wantedPanel;
    private System.Windows.Forms.Label countryLabel;
    private System.Windows.Forms.TextBox countryBox;
    private System.Windows.Forms.Label numberLabel;
    private System.Windows.Forms.TextBox numberBox;
    private System.Windows.Forms.Label notesLabel;
    private System.Windows.Forms.TextBox notesBox;
    private System.Windows.Forms.Button addWantedButton;
    private System.Windows.Forms.Button removeWantedButton;
    private System.Windows.Forms.TabPage sitesTab;
    private System.Windows.Forms.ListView sitesList;
    private System.Windows.Forms.ColumnHeader siteNameColumn;
    private System.Windows.Forms.ColumnHeader siteStatusColumn;
    private System.Windows.Forms.Label sitesHintLabel;
    private System.Windows.Forms.Panel sitesPanel;
    private System.Windows.Forms.Button addSiteButton;
    private System.Windows.Forms.Button editSiteButton;
    private System.Windows.Forms.Button removeSiteButton;
    private System.Windows.Forms.SplitContainer rightSplit;
    private System.Windows.Forms.DataGridView resultsGrid;
    private System.Windows.Forms.DataGridViewTextBoxColumn newColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn stampColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn siteColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn sellerColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn conditionColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn typeColumn;
    private System.Windows.Forms.FlowLayoutPanel filterPanel;
    private System.Windows.Forms.GroupBox conditionGroup;
    private System.Windows.Forms.FlowLayoutPanel conditionFlow;
    private System.Windows.Forms.GroupBox typeGroup;
    private System.Windows.Forms.FlowLayoutPanel typeFlow;
    private System.Windows.Forms.GroupBox websiteGroup;
    private System.Windows.Forms.FlowLayoutPanel websiteFlow;
    private System.Windows.Forms.GroupBox listedGroup;
    private System.Windows.Forms.FlowLayoutPanel listedFlow;
    private System.Windows.Forms.ComboBox listedBox;
    private System.Windows.Forms.DateTimePicker listedFromPicker;
    private System.Windows.Forms.Label listedToLabel;
    private System.Windows.Forms.DateTimePicker listedToPicker;
    private System.Windows.Forms.DataGridViewTextBoxColumn idColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn listedColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn titleColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn priceColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn quantityColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn eachColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn firstSeenColumn;
    private System.Windows.Forms.DataGridViewLinkColumn urlColumn;
    private System.Windows.Forms.ToolStripMenuItem ebayKeysItem;
    private System.Windows.Forms.ToolStripMenuItem hipStampKeyItem;
    private System.Windows.Forms.ToolStripMenuItem viewMenu;
    private System.Windows.Forms.ToolStripMenuItem browserWindowItem;
    private System.Windows.Forms.ContextMenuStrip resultsMenu;
    private System.Windows.Forms.ToolStripMenuItem copyLinkItem;
    private System.Windows.Forms.ColumnHeader siteAccessColumn;
    private System.Windows.Forms.Label emptyLabel;
    private System.Windows.Forms.TextBox logBox;
}
