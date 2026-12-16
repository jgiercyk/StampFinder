using StampFinder.Core;

namespace StampFinder.App;

/// <summary>
/// Window around the built-in browser. Normally hidden; the user opens it to pass a site's
/// check or to sign in. Closing it only hides it, because searches keep using the browser.
/// </summary>
public partial class BrowserForm : Form
{
    public BrowserForm()
    {
        InitializeComponent();
    }

    public Microsoft.Web.WebView2.WinForms.WebView2 WebView => webView;

    /// <summary>Set by the owner when the application is shutting down.</summary>
    public bool AllowClose { get; set; }

    private void goButton_Click(object sender, EventArgs e)
    {
        var text = addressBox.Text.Trim();
        if (text.Length == 0 || webView.CoreWebView2 is null) return;
        if (!text.Contains("://")) text = "https://" + text;
        if (!SearchUrlBuilder.IsHttpUrl(text, out var uri))
        {
            MessageBox.Show(this, "That is not a web address.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        webView.CoreWebView2.Navigate(uri.AbsoluteUri);
    }

    private void addressBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter) return;
        e.SuppressKeyPress = true;
        goButton_Click(sender, e);
    }

    private void webView_SourceChanged(object sender, Microsoft.Web.WebView2.Core.CoreWebView2SourceChangedEventArgs e)
    {
        if (!addressBox.Focused) addressBox.Text = webView.Source?.ToString() ?? "";
    }

    private void BrowserForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (AllowClose || e.CloseReason != CloseReason.UserClosing) return;
        e.Cancel = true;
        Hide();
    }
}
