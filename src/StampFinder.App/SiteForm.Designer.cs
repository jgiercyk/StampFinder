namespace StampFinder.App;

partial class SiteForm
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
        this.websiteLabel = new System.Windows.Forms.Label();
        this.websiteBox = new System.Windows.Forms.TextBox();
        this.researchButton = new System.Windows.Forms.Button();
        this.reportBox = new System.Windows.Forms.TextBox();
        this.fieldsPanel = new System.Windows.Forms.Panel();
        this.nameLabel = new System.Windows.Forms.Label();
        this.nameBox = new System.Windows.Forms.TextBox();
        this.accessLabel = new System.Windows.Forms.Label();
        this.accessBox = new System.Windows.Forms.ComboBox();
        this.marketplaceLabel = new System.Windows.Forms.Label();
        this.marketplaceBox = new System.Windows.Forms.TextBox();
        this.categoryLabel = new System.Windows.Forms.Label();
        this.categoryBox = new System.Windows.Forms.TextBox();
        this.templateLabel = new System.Windows.Forms.Label();
        this.templateBox = new System.Windows.Forms.TextBox();
        this.queryLabel = new System.Windows.Forms.Label();
        this.queryBox = new System.Windows.Forms.TextBox();
        this.patternLabel = new System.Windows.Forms.Label();
        this.patternBox = new System.Windows.Forms.TextBox();
        this.pagesLabel = new System.Windows.Forms.Label();
        this.pagesBox = new System.Windows.Forms.NumericUpDown();
        this.requireNumberBox = new System.Windows.Forms.CheckBox();
        this.enabledBox = new System.Windows.Forms.CheckBox();
        this.testButton = new System.Windows.Forms.Button();
        this.okButton = new System.Windows.Forms.Button();
        this.cancelButton = new System.Windows.Forms.Button();
        this.topPanel.SuspendLayout();
        this.fieldsPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.pagesBox)).BeginInit();
        this.SuspendLayout();
        //
        // topPanel
        //
        this.topPanel.Controls.Add(this.websiteLabel);
        this.topPanel.Controls.Add(this.websiteBox);
        this.topPanel.Controls.Add(this.researchButton);
        this.topPanel.Dock = System.Windows.Forms.DockStyle.Top;
        this.topPanel.Location = new System.Drawing.Point(8, 8);
        this.topPanel.Name = "topPanel";
        this.topPanel.Size = new System.Drawing.Size(768, 40);
        this.topPanel.TabIndex = 0;
        //
        // websiteLabel
        //
        this.websiteLabel.AutoSize = true;
        this.websiteLabel.Location = new System.Drawing.Point(4, 10);
        this.websiteLabel.Name = "websiteLabel";
        this.websiteLabel.Size = new System.Drawing.Size(144, 15);
        this.websiteLabel.TabIndex = 0;
        this.websiteLabel.Text = "Website name or address:";
        //
        // websiteBox
        //
        this.websiteBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.websiteBox.Location = new System.Drawing.Point(160, 7);
        this.websiteBox.MaxLength = 500;
        this.websiteBox.Name = "websiteBox";
        this.websiteBox.Size = new System.Drawing.Size(492, 23);
        this.websiteBox.TabIndex = 1;
        //
        // researchButton
        //
        this.researchButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.researchButton.Location = new System.Drawing.Point(660, 5);
        this.researchButton.Name = "researchButton";
        this.researchButton.Size = new System.Drawing.Size(104, 27);
        this.researchButton.TabIndex = 2;
        this.researchButton.Text = "&Research";
        this.researchButton.UseVisualStyleBackColor = true;
        this.researchButton.Click += new System.EventHandler(this.researchButton_Click);
        //
        // reportBox
        //
        this.reportBox.BackColor = System.Drawing.SystemColors.Window;
        this.reportBox.Dock = System.Windows.Forms.DockStyle.Fill;
        this.reportBox.Font = new System.Drawing.Font("Segoe UI", 10F);
        this.reportBox.Location = new System.Drawing.Point(8, 48);
        this.reportBox.Multiline = true;
        this.reportBox.Name = "reportBox";
        this.reportBox.ReadOnly = true;
        this.reportBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
        this.reportBox.Size = new System.Drawing.Size(768, 300);
        this.reportBox.TabIndex = 1;
        //
        // fieldsPanel
        //
        this.fieldsPanel.Controls.Add(this.nameLabel);
        this.fieldsPanel.Controls.Add(this.nameBox);
        this.fieldsPanel.Controls.Add(this.accessLabel);
        this.fieldsPanel.Controls.Add(this.accessBox);
        this.fieldsPanel.Controls.Add(this.marketplaceLabel);
        this.fieldsPanel.Controls.Add(this.marketplaceBox);
        this.fieldsPanel.Controls.Add(this.categoryLabel);
        this.fieldsPanel.Controls.Add(this.categoryBox);
        this.fieldsPanel.Controls.Add(this.templateLabel);
        this.fieldsPanel.Controls.Add(this.templateBox);
        this.fieldsPanel.Controls.Add(this.queryLabel);
        this.fieldsPanel.Controls.Add(this.queryBox);
        this.fieldsPanel.Controls.Add(this.patternLabel);
        this.fieldsPanel.Controls.Add(this.patternBox);
        this.fieldsPanel.Controls.Add(this.pagesLabel);
        this.fieldsPanel.Controls.Add(this.pagesBox);
        this.fieldsPanel.Controls.Add(this.requireNumberBox);
        this.fieldsPanel.Controls.Add(this.enabledBox);
        this.fieldsPanel.Controls.Add(this.testButton);
        this.fieldsPanel.Controls.Add(this.okButton);
        this.fieldsPanel.Controls.Add(this.cancelButton);
        this.fieldsPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.fieldsPanel.Location = new System.Drawing.Point(8, 348);
        this.fieldsPanel.Name = "fieldsPanel";
        this.fieldsPanel.Size = new System.Drawing.Size(768, 245);
        this.fieldsPanel.TabIndex = 2;
        //
        // nameLabel
        //
        this.nameLabel.AutoSize = true;
        this.nameLabel.Location = new System.Drawing.Point(4, 15);
        this.nameLabel.Name = "nameLabel";
        this.nameLabel.Size = new System.Drawing.Size(83, 15);
        this.nameLabel.TabIndex = 0;
        this.nameLabel.Text = "Display name:";
        //
        // nameBox
        //
        this.nameBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.nameBox.Location = new System.Drawing.Point(160, 12);
        this.nameBox.MaxLength = 80;
        this.nameBox.Name = "nameBox";
        this.nameBox.Size = new System.Drawing.Size(604, 23);
        this.nameBox.TabIndex = 1;
        //
        // templateLabel
        //
        this.accessLabel.AutoSize = true;
        this.accessLabel.Location = new System.Drawing.Point(4, 45);
        this.accessLabel.Name = "accessLabel";
        this.accessLabel.Size = new System.Drawing.Size(125, 15);
        this.accessLabel.TabIndex = 15;
        this.accessLabel.Text = "How to read the site:";
        this.accessBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.accessBox.FormattingEnabled = true;
        this.accessBox.Location = new System.Drawing.Point(160, 42);
        this.accessBox.Name = "accessBox";
        this.accessBox.Size = new System.Drawing.Size(170, 23);
        this.accessBox.TabIndex = 16;
        this.accessBox.SelectedIndexChanged += new System.EventHandler(this.accessBox_SelectedIndexChanged);
        this.marketplaceLabel.AutoSize = true;
        this.marketplaceLabel.Location = new System.Drawing.Point(346, 45);
        this.marketplaceLabel.Name = "marketplaceLabel";
        this.marketplaceLabel.Size = new System.Drawing.Size(110, 15);
        this.marketplaceLabel.TabIndex = 17;
        this.marketplaceLabel.Text = "eBay marketplace:";
        this.marketplaceBox.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
        this.marketplaceBox.Location = new System.Drawing.Point(462, 42);
        this.marketplaceBox.MaxLength = 15;
        this.marketplaceBox.Name = "marketplaceBox";
        this.marketplaceBox.Size = new System.Drawing.Size(90, 23);
        this.marketplaceBox.TabIndex = 18;
        this.categoryLabel.AutoSize = true;
        this.categoryLabel.Location = new System.Drawing.Point(566, 45);
        this.categoryLabel.Name = "categoryLabel";
        this.categoryLabel.Size = new System.Drawing.Size(90, 15);
        this.categoryLabel.TabIndex = 19;
        this.categoryLabel.Text = "eBay category:";
        this.categoryBox.Location = new System.Drawing.Point(664, 42);
        this.categoryBox.MaxLength = 12;
        this.categoryBox.Name = "categoryBox";
        this.categoryBox.Size = new System.Drawing.Size(100, 23);
        this.categoryBox.TabIndex = 20;
        this.templateLabel.AutoSize = true;
        this.templateLabel.Location = new System.Drawing.Point(4, 75);
        this.templateLabel.Name = "templateLabel";
        this.templateLabel.Size = new System.Drawing.Size(123, 15);
        this.templateLabel.TabIndex = 2;
        this.templateLabel.Text = "Search URL template:";
        //
        // templateBox
        //
        this.templateBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.templateBox.Location = new System.Drawing.Point(160, 72);
        this.templateBox.MaxLength = 2000;
        this.templateBox.Name = "templateBox";
        this.templateBox.Size = new System.Drawing.Size(604, 23);
        this.templateBox.TabIndex = 3;
        //
        // queryLabel
        //
        this.queryLabel.AutoSize = true;
        this.queryLabel.Location = new System.Drawing.Point(4, 105);
        this.queryLabel.Name = "queryLabel";
        this.queryLabel.Size = new System.Drawing.Size(140, 15);
        this.queryLabel.TabIndex = 4;
        this.queryLabel.Text = "Search words (format):";
        //
        // queryBox
        //
        this.queryBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.queryBox.Location = new System.Drawing.Point(160, 102);
        this.queryBox.MaxLength = 200;
        this.queryBox.Name = "queryBox";
        this.queryBox.Size = new System.Drawing.Size(604, 23);
        this.queryBox.TabIndex = 5;
        //
        // patternLabel
        //
        this.patternLabel.AutoSize = true;
        this.patternLabel.Location = new System.Drawing.Point(4, 135);
        this.patternLabel.Name = "patternLabel";
        this.patternLabel.Size = new System.Drawing.Size(105, 15);
        this.patternLabel.TabIndex = 6;
        this.patternLabel.Text = "Item link pattern:";
        //
        // patternBox
        //
        this.patternBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.patternBox.Location = new System.Drawing.Point(160, 132);
        this.patternBox.MaxLength = 500;
        this.patternBox.Name = "patternBox";
        this.patternBox.Size = new System.Drawing.Size(604, 23);
        this.patternBox.TabIndex = 7;
        //
        // pagesLabel
        //
        this.pagesLabel.AutoSize = true;
        this.pagesLabel.Location = new System.Drawing.Point(4, 166);
        this.pagesLabel.Name = "pagesLabel";
        this.pagesLabel.Size = new System.Drawing.Size(66, 15);
        this.pagesLabel.TabIndex = 8;
        this.pagesLabel.Text = "Max pages:";
        //
        // pagesBox
        //
        this.pagesBox.Location = new System.Drawing.Point(160, 163);
        this.pagesBox.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
        this.pagesBox.Name = "pagesBox";
        this.pagesBox.Size = new System.Drawing.Size(56, 23);
        this.pagesBox.TabIndex = 9;
        this.pagesBox.Value = new decimal(new int[] {
            1,
            0,
            0,
            0});
        //
        // requireNumberBox
        //
        this.requireNumberBox.AutoSize = true;
        this.requireNumberBox.Location = new System.Drawing.Point(240, 165);
        this.requireNumberBox.Name = "requireNumberBox";
        this.requireNumberBox.Size = new System.Drawing.Size(275, 19);
        this.requireNumberBox.TabIndex = 10;
        this.requireNumberBox.Text = "Listing title must contain the Scott number";
        this.requireNumberBox.UseVisualStyleBackColor = true;
        //
        // enabledBox
        //
        this.enabledBox.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.enabledBox.AutoSize = true;
        this.enabledBox.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        this.enabledBox.Location = new System.Drawing.Point(560, 165);
        this.enabledBox.Name = "enabledBox";
        this.enabledBox.Size = new System.Drawing.Size(204, 19);
        this.enabledBox.TabIndex = 11;
        this.enabledBox.Text = "Enabled (include in searches)";
        this.enabledBox.UseVisualStyleBackColor = true;
        //
        // testButton
        //
        this.testButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
        this.testButton.Location = new System.Drawing.Point(4, 208);
        this.testButton.Name = "testButton";
        this.testButton.Size = new System.Drawing.Size(110, 28);
        this.testButton.TabIndex = 12;
        this.testButton.Text = "&Test Search";
        this.testButton.UseVisualStyleBackColor = true;
        this.testButton.Click += new System.EventHandler(this.testButton_Click);
        //
        // okButton
        //
        this.okButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.okButton.Location = new System.Drawing.Point(578, 208);
        this.okButton.Name = "okButton";
        this.okButton.Size = new System.Drawing.Size(90, 28);
        this.okButton.TabIndex = 13;
        this.okButton.Text = "OK";
        this.okButton.UseVisualStyleBackColor = true;
        this.okButton.Click += new System.EventHandler(this.okButton_Click);
        //
        // cancelButton
        //
        this.cancelButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        this.cancelButton.Location = new System.Drawing.Point(674, 208);
        this.cancelButton.Name = "cancelButton";
        this.cancelButton.Size = new System.Drawing.Size(90, 28);
        this.cancelButton.TabIndex = 14;
        this.cancelButton.Text = "Cancel";
        this.cancelButton.UseVisualStyleBackColor = true;
        //
        // SiteForm
        //
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.CancelButton = this.cancelButton;
        this.ClientSize = new System.Drawing.Size(784, 601);
        this.Controls.Add(this.reportBox);
        this.Controls.Add(this.fieldsPanel);
        this.Controls.Add(this.topPanel);
        this.MinimizeBox = false;
        this.MinimumSize = new System.Drawing.Size(800, 560);
        this.Name = "SiteForm";
        this.Padding = new System.Windows.Forms.Padding(8);
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Website";
        this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.SiteForm_FormClosed);
        this.topPanel.ResumeLayout(false);
        this.topPanel.PerformLayout();
        this.fieldsPanel.ResumeLayout(false);
        this.fieldsPanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this.pagesBox)).EndInit();
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    #endregion

    private System.Windows.Forms.Panel topPanel;
    private System.Windows.Forms.Label websiteLabel;
    private System.Windows.Forms.TextBox websiteBox;
    private System.Windows.Forms.Button researchButton;
    private System.Windows.Forms.TextBox reportBox;
    private System.Windows.Forms.Panel fieldsPanel;
    private System.Windows.Forms.Label nameLabel;
    private System.Windows.Forms.TextBox nameBox;
    private System.Windows.Forms.Label accessLabel;
    private System.Windows.Forms.ComboBox accessBox;
    private System.Windows.Forms.Label marketplaceLabel;
    private System.Windows.Forms.TextBox marketplaceBox;
    private System.Windows.Forms.Label categoryLabel;
    private System.Windows.Forms.TextBox categoryBox;
    private System.Windows.Forms.Label templateLabel;
    private System.Windows.Forms.TextBox templateBox;
    private System.Windows.Forms.Label queryLabel;
    private System.Windows.Forms.TextBox queryBox;
    private System.Windows.Forms.Label patternLabel;
    private System.Windows.Forms.TextBox patternBox;
    private System.Windows.Forms.Label pagesLabel;
    private System.Windows.Forms.NumericUpDown pagesBox;
    private System.Windows.Forms.CheckBox requireNumberBox;
    private System.Windows.Forms.CheckBox enabledBox;
    private System.Windows.Forms.Button testButton;
    private System.Windows.Forms.Button okButton;
    private System.Windows.Forms.Button cancelButton;
}
