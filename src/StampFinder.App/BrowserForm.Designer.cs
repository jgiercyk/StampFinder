namespace StampFinder.App;

partial class BrowserForm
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
        this.addressLabel = new System.Windows.Forms.Label();
        this.addressBox = new System.Windows.Forms.TextBox();
        this.goButton = new System.Windows.Forms.Button();
        this.hintLabel = new System.Windows.Forms.Label();
        this.webView = new Microsoft.Web.WebView2.WinForms.WebView2();
        this.topPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.webView)).BeginInit();
        this.SuspendLayout();
        //
        // topPanel
        //
        this.topPanel.Controls.Add(this.addressLabel);
        this.topPanel.Controls.Add(this.addressBox);
        this.topPanel.Controls.Add(this.goButton);
        this.topPanel.Dock = System.Windows.Forms.DockStyle.Top;
        this.topPanel.Location = new System.Drawing.Point(0, 0);
        this.topPanel.Name = "topPanel";
        this.topPanel.Size = new System.Drawing.Size(1084, 38);
        this.topPanel.TabIndex = 0;
        //
        // addressLabel
        //
        this.addressLabel.AutoSize = true;
        this.addressLabel.Location = new System.Drawing.Point(8, 11);
        this.addressLabel.Name = "addressLabel";
        this.addressLabel.Size = new System.Drawing.Size(52, 15);
        this.addressLabel.TabIndex = 0;
        this.addressLabel.Text = "Address:";
        //
        // addressBox
        //
        this.addressBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.addressBox.Location = new System.Drawing.Point(68, 8);
        this.addressBox.MaxLength = 2000;
        this.addressBox.Name = "addressBox";
        this.addressBox.Size = new System.Drawing.Size(922, 23);
        this.addressBox.TabIndex = 1;
        this.addressBox.KeyDown += new System.Windows.Forms.KeyEventHandler(this.addressBox_KeyDown);
        //
        // goButton
        //
        this.goButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.goButton.Location = new System.Drawing.Point(998, 6);
        this.goButton.Name = "goButton";
        this.goButton.Size = new System.Drawing.Size(78, 26);
        this.goButton.TabIndex = 2;
        this.goButton.Text = "&Go";
        this.goButton.UseVisualStyleBackColor = true;
        this.goButton.Click += new System.EventHandler(this.goButton_Click);
        //
        // hintLabel
        //
        this.hintLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.hintLabel.Location = new System.Drawing.Point(0, 637);
        this.hintLabel.Name = "hintLabel";
        this.hintLabel.Padding = new System.Windows.Forms.Padding(6, 0, 0, 0);
        this.hintLabel.Size = new System.Drawing.Size(1084, 24);
        this.hintLabel.TabIndex = 2;
        this.hintLabel.Text = "This is the browser StampFinder searches with. Pass a site\'s check or sign in here once; it is remembered. Closing this window only hides it.";
        this.hintLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // webView
        //
        this.webView.AllowExternalDrop = false;
        this.webView.CreationProperties = null;
        this.webView.DefaultBackgroundColor = System.Drawing.Color.White;
        this.webView.Dock = System.Windows.Forms.DockStyle.Fill;
        this.webView.Location = new System.Drawing.Point(0, 38);
        this.webView.Name = "webView";
        this.webView.Size = new System.Drawing.Size(1084, 599);
        this.webView.TabIndex = 1;
        this.webView.ZoomFactor = 1D;
        this.webView.SourceChanged += new System.EventHandler<Microsoft.Web.WebView2.Core.CoreWebView2SourceChangedEventArgs>(this.webView_SourceChanged);
        //
        // BrowserForm
        //
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(1084, 661);
        this.Controls.Add(this.webView);
        this.Controls.Add(this.hintLabel);
        this.Controls.Add(this.topPanel);
        this.MinimumSize = new System.Drawing.Size(640, 400);
        this.Name = "BrowserForm";
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "StampFinder Browser";
        this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.BrowserForm_FormClosing);
        this.topPanel.ResumeLayout(false);
        this.topPanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this.webView)).EndInit();
        this.ResumeLayout(false);
    }

    #endregion

    private System.Windows.Forms.Panel topPanel;
    private System.Windows.Forms.Label addressLabel;
    private System.Windows.Forms.TextBox addressBox;
    private System.Windows.Forms.Button goButton;
    private System.Windows.Forms.Label hintLabel;
    private Microsoft.Web.WebView2.WinForms.WebView2 webView;
}
