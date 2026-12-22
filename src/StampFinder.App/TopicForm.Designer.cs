namespace StampFinder.App;

partial class TopicForm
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
        this.topPanel = new System.Windows.Forms.Panel();
        this.components = new System.ComponentModel.Container();
        this.toolTip = new System.Windows.Forms.ToolTip(this.components);
        this.hintLabel = new System.Windows.Forms.Label();
        this.topicLabel = new System.Windows.Forms.Label();
        this.topicBox = new System.Windows.Forms.ComboBox();
        this.refreshTopicsLink = new System.Windows.Forms.LinkLabel();
        this.keywordsLabel = new System.Windows.Forms.Label();
        this.keywordsBox = new System.Windows.Forms.TextBox();
        this.findButton = new System.Windows.Forms.Button();
        this.ebayTopicLabel = new System.Windows.Forms.Label();
        this.ebayTopicBox = new System.Windows.Forms.ComboBox();
        this.ebayHintLabel = new System.Windows.Forms.Label();
        this.grid = new System.Windows.Forms.DataGridView();
        this.tickColumn = new System.Windows.Forms.DataGridViewCheckBoxColumn();
        this.countryColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.numberColumn = new System.Windows.Forms.DataGridViewLinkColumn();
        this.descriptionColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.keywordColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.statusColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
        this.bottomPanel = new System.Windows.Forms.Panel();
        this.statusLabel = new System.Windows.Forms.Label();
        this.tickAllButton = new System.Windows.Forms.Button();
        this.addButton = new System.Windows.Forms.Button();
        this.listNameLabel = new System.Windows.Forms.Label();
        this.listNameBox = new System.Windows.Forms.TextBox();
        this.findLabel = new System.Windows.Forms.Label();
        this.findBox = new System.Windows.Forms.TextBox();
        this.addToListButton = new System.Windows.Forms.Button();
        this.closeButton = new System.Windows.Forms.Button();
        this.topPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
        this.bottomPanel.SuspendLayout();
        this.SuspendLayout();
        //
        // topPanel
        //
        this.topPanel.Controls.Add(this.hintLabel);
        this.topPanel.Controls.Add(this.topicLabel);
        this.topPanel.Controls.Add(this.topicBox);
        this.topPanel.Controls.Add(this.refreshTopicsLink);
        this.topPanel.Controls.Add(this.keywordsLabel);
        this.topPanel.Controls.Add(this.keywordsBox);
        this.topPanel.Controls.Add(this.findButton);
        this.topPanel.Controls.Add(this.ebayTopicLabel);
        this.topPanel.Controls.Add(this.ebayTopicBox);
        this.topPanel.Controls.Add(this.ebayHintLabel);
        this.topPanel.Dock = System.Windows.Forms.DockStyle.Top;
        this.topPanel.Location = new System.Drawing.Point(0, 0);
        this.topPanel.Name = "topPanel";
        this.topPanel.Size = new System.Drawing.Size(884, 152);
        this.topPanel.TabIndex = 0;
        //
        // toolTip
        //
        this.toolTip.AutoPopDelay = 30000;
        this.toolTip.InitialDelay = 400;
        this.toolTip.ReshowDelay = 100;
        string topicTip = "A shortcut for filling in the search words. Pick a topic name (from the American Topical Association's public list) or type your own.\nIt is not searched itself: choosing a topic only rewrites the Search words box.";
        string wordsTip = "What is actually searched, separated by commas. Edit them freely; what is in this box when you click Find Stamps is what counts.\nEach word is searched in the Mystic catalogue and, with eBay keys set, in eBay's stamps of every country.";
        string ebayTip = "An extra source, used as well as the search words (it does not replace them). eBay lets sellers file US stamps under a topic;\nthe numbers several different sellers filed under this one are suggested too. Picked automatically from the search words. Choose (none) to leave it out.";
        string listTip = "Name of a list to put the ticked stamps on, instead of the custom list. Type a new name to start a list,\nor the name of a list of your own (for example one started from a Mystic topic) to add to it. Stamps already on it are skipped.";
        this.toolTip.SetToolTip(this.topicLabel, topicTip);
        this.toolTip.SetToolTip(this.topicBox, topicTip);
        this.toolTip.SetToolTip(this.keywordsLabel, wordsTip);
        this.toolTip.SetToolTip(this.keywordsBox, wordsTip);
        this.toolTip.SetToolTip(this.ebayTopicLabel, ebayTip);
        this.toolTip.SetToolTip(this.ebayTopicBox, ebayTip);
        this.toolTip.SetToolTip(this.listNameLabel, listTip);
        this.toolTip.SetToolTip(this.listNameBox, listTip);
        this.toolTip.SetToolTip(this.findButton, "Runs every source one after the other: Mystic for each search word, eBay listings filed under the eBay topic, then eBay worldwide for each search word. The results share one table.");
        //
        // hintLabel
        //
        this.hintLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.hintLabel.Location = new System.Drawing.Point(12, 8);
        this.hintLabel.Name = "hintLabel";
        this.hintLabel.Size = new System.Drawing.Size(860, 34);
        this.hintLabel.TabIndex = 0;
        this.hintLabel.Text = "Pick a topic from the American Topical Association's list of checklist topics, or type your own. StampFinder searches the Mystic catalogue (US stamps) and eBay listings of every country for the search words, and reads the Scott numbers in eBay listings filed under the eBay topic. A starting point, not a complete checklist.";
        //
        // topicLabel
        //
        this.topicLabel.AutoSize = true;
        this.topicLabel.Location = new System.Drawing.Point(12, 52);
        this.topicLabel.Name = "topicLabel";
        this.topicLabel.TabIndex = 1;
        this.topicLabel.Text = "&Topic:";
        //
        // topicBox
        //
        this.topicBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.topicBox.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.topicBox.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.topicBox.DropDownHeight = 320;
        this.topicBox.Location = new System.Drawing.Point(110, 48);
        this.topicBox.MaxLength = 120;
        this.topicBox.Name = "topicBox";
        this.topicBox.Size = new System.Drawing.Size(606, 23);
        this.topicBox.TabIndex = 2;
        this.topicBox.TextChanged += new System.EventHandler(this.topicBox_TextChanged);
        this.topicBox.SelectedIndexChanged += new System.EventHandler(this.topicBox_TextChanged);
        //
        // refreshTopicsLink
        //
        this.refreshTopicsLink.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.refreshTopicsLink.Location = new System.Drawing.Point(724, 48);
        this.refreshTopicsLink.Name = "refreshTopicsLink";
        this.refreshTopicsLink.Size = new System.Drawing.Size(148, 23);
        this.refreshTopicsLink.TabIndex = 3;
        this.refreshTopicsLink.TabStop = true;
        this.refreshTopicsLink.Text = "Read the topic list again";
        this.refreshTopicsLink.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        this.refreshTopicsLink.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.refreshTopicsLink_LinkClicked);
        //
        // keywordsLabel
        //
        this.keywordsLabel.AutoSize = true;
        this.keywordsLabel.Location = new System.Drawing.Point(12, 86);
        this.keywordsLabel.Name = "keywordsLabel";
        this.keywordsLabel.TabIndex = 4;
        this.keywordsLabel.Text = "&Search words:";
        //
        // keywordsBox
        //
        this.keywordsBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.keywordsBox.Location = new System.Drawing.Point(110, 82);
        this.keywordsBox.MaxLength = 200;
        this.keywordsBox.Name = "keywordsBox";
        this.keywordsBox.PlaceholderText = "Words separated by commas, for example: radio, telegraph";
        this.keywordsBox.Size = new System.Drawing.Size(606, 23);
        this.keywordsBox.TabIndex = 5;
        this.keywordsBox.TextChanged += new System.EventHandler(this.keywordsBox_TextChanged);
        this.keywordsBox.KeyDown += new System.Windows.Forms.KeyEventHandler(this.keywordsBox_KeyDown);
        //
        // findButton
        //
        this.findButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.findButton.Location = new System.Drawing.Point(724, 110);
        this.findButton.Name = "findButton";
        this.findButton.Size = new System.Drawing.Size(148, 34);
        this.findButton.TabIndex = 8;
        this.findButton.Text = "Find Stamps";
        this.findButton.Click += new System.EventHandler(this.findButton_Click);
        //
        // ebayTopicLabel
        //
        this.ebayTopicLabel.AutoSize = true;
        this.ebayTopicLabel.Location = new System.Drawing.Point(12, 120);
        this.ebayTopicLabel.Name = "ebayTopicLabel";
        this.ebayTopicLabel.TabIndex = 6;
        this.ebayTopicLabel.Text = "&eBay topic:";
        //
        // ebayTopicBox
        //
        this.ebayTopicBox.DropDownHeight = 320;
        this.ebayTopicBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.ebayTopicBox.Location = new System.Drawing.Point(110, 116);
        this.ebayTopicBox.Name = "ebayTopicBox";
        this.ebayTopicBox.Size = new System.Drawing.Size(220, 23);
        this.ebayTopicBox.TabIndex = 7;
        this.ebayTopicBox.SelectedIndexChanged += new System.EventHandler(this.ebayTopicBox_SelectedIndexChanged);
        //
        // ebayHintLabel
        //
        this.ebayHintLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.ebayHintLabel.AutoEllipsis = true;
        this.ebayHintLabel.Location = new System.Drawing.Point(338, 116);
        this.ebayHintLabel.Name = "ebayHintLabel";
        this.ebayHintLabel.Size = new System.Drawing.Size(378, 23);
        this.ebayHintLabel.TabIndex = 9;
        this.ebayHintLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // grid
        //
        this.grid.AllowUserToAddRows = false;
        this.grid.AllowUserToDeleteRows = false;
        this.grid.AllowUserToResizeRows = false;
        this.grid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.tickColumn,
            this.countryColumn,
            this.numberColumn,
            this.descriptionColumn,
            this.keywordColumn,
            this.statusColumn});
        this.grid.Dock = System.Windows.Forms.DockStyle.Fill;
        this.grid.Location = new System.Drawing.Point(0, 152);
        this.grid.Name = "grid";
        this.grid.RowHeadersVisible = false;
        this.grid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
        this.grid.Size = new System.Drawing.Size(884, 387);
        this.grid.TabIndex = 1;
        this.grid.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.grid_CellContentClick);
        this.grid.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.grid_CellValueChanged);
        this.grid.CurrentCellDirtyStateChanged += new System.EventHandler(this.grid_CurrentCellDirtyStateChanged);
        //
        // tickColumn
        //
        this.tickColumn.HeaderText = "Add";
        this.tickColumn.Name = "tickColumn";
        this.tickColumn.Width = 50;
        //
        // countryColumn
        //
        this.countryColumn.HeaderText = "Country";
        this.countryColumn.Name = "countryColumn";
        this.countryColumn.ReadOnly = true;
        this.countryColumn.Width = 120;
        //
        // numberColumn
        //
        this.numberColumn.HeaderText = "Scott #";
        this.numberColumn.Name = "numberColumn";
        this.numberColumn.ReadOnly = true;
        this.numberColumn.ToolTipText = "Click a number to open the stamp's catalogue page";
        this.numberColumn.TrackVisitedState = false;
        this.numberColumn.Width = 90;
        //
        // descriptionColumn
        //
        this.descriptionColumn.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
        this.descriptionColumn.HeaderText = "Stamp";
        this.descriptionColumn.Name = "descriptionColumn";
        this.descriptionColumn.ReadOnly = true;
        //
        // keywordColumn
        //
        this.keywordColumn.HeaderText = "Found by";
        this.keywordColumn.Name = "keywordColumn";
        this.keywordColumn.ReadOnly = true;
        this.keywordColumn.Width = 230;
        //
        // statusColumn
        //
        this.statusColumn.HeaderText = "";
        this.statusColumn.Name = "statusColumn";
        this.statusColumn.ReadOnly = true;
        this.statusColumn.Width = 100;
        //
        // bottomPanel
        //
        this.bottomPanel.Controls.Add(this.statusLabel);
        this.bottomPanel.Controls.Add(this.findLabel);
        this.bottomPanel.Controls.Add(this.findBox);
        this.bottomPanel.Controls.Add(this.tickAllButton);
        this.bottomPanel.Controls.Add(this.addButton);
        this.bottomPanel.Controls.Add(this.closeButton);
        this.bottomPanel.Controls.Add(this.listNameLabel);
        this.bottomPanel.Controls.Add(this.listNameBox);
        this.bottomPanel.Controls.Add(this.addToListButton);
        this.bottomPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.bottomPanel.Location = new System.Drawing.Point(0, 465);
        this.bottomPanel.Name = "bottomPanel";
        this.bottomPanel.Size = new System.Drawing.Size(884, 96);
        this.bottomPanel.TabIndex = 2;
        //
        // statusLabel
        //
        this.statusLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.statusLabel.AutoEllipsis = true;
        this.statusLabel.Location = new System.Drawing.Point(12, 4);
        this.statusLabel.Name = "statusLabel";
        this.statusLabel.Size = new System.Drawing.Size(440, 48);
        this.statusLabel.TabIndex = 0;
        this.statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // findLabel
        //
        this.findLabel.AutoSize = true;
        this.findLabel.Location = new System.Drawing.Point(12, 62);
        this.findLabel.Name = "findLabel";
        this.findLabel.TabIndex = 7;
        this.findLabel.Text = "F&ind:";
        //
        // findBox
        //
        this.findBox.Location = new System.Drawing.Point(50, 58);
        this.findBox.MaxLength = 100;
        this.findBox.Name = "findBox";
        this.findBox.PlaceholderText = "Search these suggestions";
        this.findBox.Size = new System.Drawing.Size(180, 23);
        this.findBox.TabIndex = 8;
        this.toolTip.SetToolTip(this.findBox, "Show only the rows that contain what you type, in any column. Several words: every one must appear (for example 1881 rapid). Clear the box to see everything. Tick / Untick All then works on the rows on show; stamps already ticked stay ticked while hidden.");
        this.findBox.TextChanged += new System.EventHandler(this.findBox_TextChanged);
        //
        // tickAllButton
        //
        this.tickAllButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.tickAllButton.Location = new System.Drawing.Point(460, 11);
        this.tickAllButton.Name = "tickAllButton";
        this.tickAllButton.Size = new System.Drawing.Size(110, 34);
        this.tickAllButton.TabIndex = 1;
        this.tickAllButton.Text = "Tick / Untick All";
        this.tickAllButton.Click += new System.EventHandler(this.tickAllButton_Click);
        //
        // addButton
        //
        this.addButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.addButton.Location = new System.Drawing.Point(578, 11);
        this.addButton.Name = "addButton";
        this.addButton.Size = new System.Drawing.Size(196, 34);
        this.addButton.TabIndex = 2;
        this.addButton.Text = "&Add Ticked to Custom List";
        this.addButton.Click += new System.EventHandler(this.addButton_Click);
        //
        // listNameLabel
        //
        this.listNameLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.listNameLabel.Location = new System.Drawing.Point(250, 60);
        this.listNameLabel.Name = "listNameLabel";
        this.listNameLabel.Size = new System.Drawing.Size(120, 20);
        this.listNameLabel.TabIndex = 4;
        this.listNameLabel.Text = "Or a list of its &own:";
        this.listNameLabel.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        //
        // listNameBox
        //
        this.listNameBox.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.listNameBox.Location = new System.Drawing.Point(376, 58);
        this.listNameBox.MaxLength = 120;
        this.listNameBox.Name = "listNameBox";
        this.listNameBox.PlaceholderText = "List name, for example Telegraph";
        this.listNameBox.Size = new System.Drawing.Size(194, 23);
        this.listNameBox.TabIndex = 5;
        this.listNameBox.TextChanged += new System.EventHandler(this.listNameBox_TextChanged);
        //
        // addToListButton
        //
        this.addToListButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.addToListButton.Location = new System.Drawing.Point(578, 52);
        this.addToListButton.Name = "addToListButton";
        this.addToListButton.Size = new System.Drawing.Size(196, 34);
        this.addToListButton.TabIndex = 6;
        this.addToListButton.Text = "Add Ticked to &This List";
        this.addToListButton.Click += new System.EventHandler(this.addToListButton_Click);
        //
        // closeButton
        //
        this.closeButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.closeButton.Location = new System.Drawing.Point(782, 11);
        this.closeButton.Name = "closeButton";
        this.closeButton.Size = new System.Drawing.Size(90, 34);
        this.closeButton.TabIndex = 3;
        this.closeButton.Text = "Close";
        this.closeButton.Click += new System.EventHandler(this.closeButton_Click);
        //
        // TopicForm
        //
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(984, 600);
        this.Controls.Add(this.grid);
        this.Controls.Add(this.topPanel);
        this.Controls.Add(this.bottomPanel);
        this.MinimizeBox = false;
        this.MinimumSize = new System.Drawing.Size(760, 420);
        this.Name = "TopicForm";
        this.ShowIcon = false;
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Suggest Stamps for a Topic";
        this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.TopicForm_FormClosed);
        this.Shown += new System.EventHandler(this.TopicForm_Shown);
        this.topPanel.ResumeLayout(false);
        this.topPanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
        this.bottomPanel.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    #endregion

    private System.Windows.Forms.Panel topPanel;
    private System.Windows.Forms.ToolTip toolTip;
    private System.Windows.Forms.Label hintLabel;
    private System.Windows.Forms.Label findLabel;
    private System.Windows.Forms.TextBox findBox;
    private System.Windows.Forms.Label topicLabel;
    private System.Windows.Forms.ComboBox topicBox;
    private System.Windows.Forms.LinkLabel refreshTopicsLink;
    private System.Windows.Forms.Label keywordsLabel;
    private System.Windows.Forms.TextBox keywordsBox;
    private System.Windows.Forms.Button findButton;
    private System.Windows.Forms.Label ebayTopicLabel;
    private System.Windows.Forms.ComboBox ebayTopicBox;
    private System.Windows.Forms.Label ebayHintLabel;
    private System.Windows.Forms.DataGridView grid;
    private System.Windows.Forms.DataGridViewCheckBoxColumn tickColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn countryColumn;
    private System.Windows.Forms.DataGridViewLinkColumn numberColumn;
    private System.Windows.Forms.Label listNameLabel;
    private System.Windows.Forms.TextBox listNameBox;
    private System.Windows.Forms.Button addToListButton;
    private System.Windows.Forms.DataGridViewTextBoxColumn descriptionColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn keywordColumn;
    private System.Windows.Forms.DataGridViewTextBoxColumn statusColumn;
    private System.Windows.Forms.Panel bottomPanel;
    private System.Windows.Forms.Label statusLabel;
    private System.Windows.Forms.Button tickAllButton;
    private System.Windows.Forms.Button addButton;
    private System.Windows.Forms.Button closeButton;
}
