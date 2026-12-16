namespace StampFinder.App;

partial class StampPictureForm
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
        this.bottomPanel = new System.Windows.Forms.Panel();
        this.sourceLink = new System.Windows.Forms.LinkLabel();
        this.captionLabel = new System.Windows.Forms.Label();
        this.webView = new Microsoft.Web.WebView2.WinForms.WebView2();
        this.bottomPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.webView)).BeginInit();
        this.SuspendLayout();
        //
        // bottomPanel
        //
        this.bottomPanel.BackColor = System.Drawing.SystemColors.Control;
        this.bottomPanel.Controls.Add(this.sourceLink);
        this.bottomPanel.Controls.Add(this.captionLabel);
        this.bottomPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.bottomPanel.Location = new System.Drawing.Point(0, 555);
        this.bottomPanel.Name = "bottomPanel";
        this.bottomPanel.Padding = new System.Windows.Forms.Padding(8, 4, 8, 4);
        this.bottomPanel.Size = new System.Drawing.Size(684, 86);
        this.bottomPanel.TabIndex = 2;
        //
        // sourceLink
        //
        this.sourceLink.Dock = System.Windows.Forms.DockStyle.Fill;
        this.sourceLink.Location = new System.Drawing.Point(8, 60);
        this.sourceLink.Name = "sourceLink";
        this.sourceLink.Size = new System.Drawing.Size(668, 22);
        this.sourceLink.TabIndex = 1;
        this.sourceLink.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        this.sourceLink.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.sourceLink_LinkClicked);
        //
        // captionLabel
        //
        this.captionLabel.AutoEllipsis = true;
        this.captionLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this.captionLabel.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
        this.captionLabel.Location = new System.Drawing.Point(8, 4);
        this.captionLabel.Name = "captionLabel";
        this.captionLabel.Size = new System.Drawing.Size(668, 56);
        this.captionLabel.TabIndex = 0;
        this.captionLabel.UseMnemonic = false;
        this.captionLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // webView
        //
        this.webView.AllowExternalDrop = false;
        this.webView.CreationProperties = null;
        this.webView.DefaultBackgroundColor = System.Drawing.Color.White;
        this.webView.Dock = System.Windows.Forms.DockStyle.Fill;
        this.webView.Location = new System.Drawing.Point(0, 0);
        this.webView.Name = "webView";
        this.webView.Size = new System.Drawing.Size(684, 555);
        this.webView.TabIndex = 1;
        this.webView.Visible = false;
        this.webView.ZoomFactor = 1D;
        //
        // StampPictureForm
        //
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.BackColor = System.Drawing.Color.White;
        this.ClientSize = new System.Drawing.Size(684, 641);
        this.Controls.Add(this.webView);
        this.Controls.Add(this.bottomPanel);
        this.MinimizeBox = false;
        this.MinimumSize = new System.Drawing.Size(420, 360);
        this.Name = "StampPictureForm";
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Stamp picture";
        this.bottomPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this.webView)).EndInit();
        this.ResumeLayout(false);
    }

    #endregion

    private System.Windows.Forms.Panel bottomPanel;
    private System.Windows.Forms.LinkLabel sourceLink;
    private System.Windows.Forms.Label captionLabel;
    private Microsoft.Web.WebView2.WinForms.WebView2 webView;
}
