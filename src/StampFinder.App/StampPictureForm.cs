using Microsoft.Web.WebView2.Core;
using StampFinder.Core;

namespace StampFinder.App;

/// <summary>
/// Pop-up for one stamp: either its catalogue picture, or (when the catalogue has none) an
/// image search, both drawn by the built-in browser control. UI thread only.
/// </summary>
public partial class StampPictureForm : Form
{
    private string _pageUrl = "";

    public StampPictureForm()
    {
        InitializeComponent();
    }

    public void ShowLooking(string stampKey, string siteName)
    {
        Text = $"{stampKey} - picture";
        webView.Visible = false;
        captionLabel.Text = $"Looking up {stampKey} on {siteName}...";
        SetLink("", "");
    }

    /// <summary>
    /// Draws the picture in the browser control rather than a PictureBox: the dealer's image
    /// server sends some pictures as WebP, which Windows' own picture control cannot decode.
    /// </summary>
    public async Task ShowPictureAsync(string stampKey, StampPicture found, string siteName, CoreWebView2Environment environment)
    {
        Text = $"{stampKey} - picture";
        captionLabel.Text = found.Title;
        SetLink($"Picture from {siteName} - open this stamp's page there", found.PageUrl);
        await webView.EnsureCoreWebView2Async(environment);
        var source = System.Net.WebUtility.HtmlEncode(found.ImageUrl);
        var caption = System.Net.WebUtility.HtmlEncode(found.Title);
        webView.CoreWebView2.NavigateToString(
            "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><style>" +
            "html,body{margin:0;height:100%;background:#fff;overflow:hidden}" +
            "img{width:100%;height:100%;object-fit:contain;display:block}" +
            "</style></head><body>" +
            $"<img src=\"{source}\" alt=\"{caption}\"></body></html>");
        webView.Visible = true;
    }

    public async Task ShowImageSearchAsync(string stampKey, string reason, string searchWords, Uri address, CoreWebView2Environment environment)
    {
        Text = $"{stampKey} - pictures";
        captionLabel.Text = $"{reason} Showing an image search for \"{searchWords}\" instead - other people's photos, so check the picture really is {stampKey}.";
        SetLink("", "");
        await webView.EnsureCoreWebView2Async(environment);
        webView.CoreWebView2.Navigate(address.AbsoluteUri);
        webView.Visible = true;
    }

    private void SetLink(string text, string pageUrl)
    {
        _pageUrl = pageUrl;
        sourceLink.Text = text;
        sourceLink.Visible = text.Length > 0;
    }

    private void sourceLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        if (!SearchUrlBuilder.IsHttpUrl(_pageUrl, out var uri)) return;
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, $"Could not open {uri}: {ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
