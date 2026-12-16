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
        this.hintLabel = new System.Windows.Forms.Label();
        this.webView = new Microsoft.Web.WebView2.WinForms.WebView2();
        ((System.ComponentModel.ISupportInitialize)(this.webView)).BeginInit();
        this.SuspendLayout();
        //
        // hintLabel
        //
        this.hintLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.hintLabel.Location = new System.Drawing.Point(0, 617);
        this.hintLabel.Name = "hintLabel";
        this.hintLabel.Padding = new System.Windows.Forms.Padding(6, 0, 0, 0);
        this.hintLabel.Size = new System.Drawing.Size(884, 24);
        this.hintLabel.TabIndex = 1;
        this.hintLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // webView
        //
        this.webView.AllowExternalDrop = false;
        this.webView.CreationProperties = null;
        this.webView.DefaultBackgroundColor = System.Drawing.Color.White;
        this.webView.Dock = System.Windows.Forms.DockStyle.Fill;
        this.webView.Location = new System.Drawing.Point(0, 0);
        this.webView.Name = "webView";
        this.webView.Size = new System.Drawing.Size(884, 617);
        this.webView.TabIndex = 0;
        this.webView.ZoomFactor = 1D;
        //
        // StampPictureForm
        //
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(884, 641);
        this.Controls.Add(this.webView);
        this.Controls.Add(this.hintLabel);
        this.MinimizeBox = false;
        this.MinimumSize = new System.Drawing.Size(480, 360);
        this.Name = "StampPictureForm";
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Stamp pictures";
        ((System.ComponentModel.ISupportInitialize)(this.webView)).EndInit();
        this.ResumeLayout(false);
    }

    #endregion

    private System.Windows.Forms.Label hintLabel;
    private Microsoft.Web.WebView2.WinForms.WebView2 webView;
}
