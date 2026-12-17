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
    private bool _opensLinksOutside;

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
    /// <param name="sellerPhoto">True when the picture is a seller's photo from a listing, not the catalogue's own picture.</param>
    public async Task ShowPictureAsync(string stampKey, StampPicture found, string siteName, CoreWebView2Environment environment, bool sellerPhoto = false)
    {
        Text = $"{stampKey} - picture";
        captionLabel.Text = sellerPhoto
            ? $"\"{found.Title}\" - a seller's photo from a listing on {siteName}, so check it really is {stampKey}."
            : found.Title;
        SetLink(sellerPhoto
            ? $"Seller's photo from {siteName} - click the picture or here to open that listing"
            : $"Picture from {siteName} - click the picture or here to open this stamp's page there", found.PageUrl);
        await webView.EnsureCoreWebView2Async(environment);
        OpenLinksOutside();
        var source = System.Net.WebUtility.HtmlEncode(found.ImageUrl);
        var caption = System.Net.WebUtility.HtmlEncode(found.Title);
        // Clicking the picture opens the stamp's own page at the dealer, when the dealer has one.
        var hasPage = SearchUrlBuilder.IsHttpUrl(found.PageUrl, out var page);
        var open = hasPage ? $"<a href=\"{System.Net.WebUtility.HtmlEncode(page.AbsoluteUri)}\" target=\"_blank\" title=\"Open on {System.Net.WebUtility.HtmlEncode(siteName)}\">" : "";
        var close = hasPage ? "</a>" : "";
        webView.CoreWebView2.NavigateToString(
            "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><style>" +
            "html,body{margin:0;height:100%;background:#fff;overflow:hidden}" +
            "a{display:block;width:100%;height:100%}" +
            "img{width:100%;height:100%;object-fit:contain;display:block}" +
            "</style></head><body>" +
            $"{open}<img src=\"{source}\" alt=\"{caption}\">{close}</body></html>");
        webView.Visible = true;
    }

    public async Task ShowImageSearchAsync(string stampKey, string reason, string searchWords, Uri address, CoreWebView2Environment environment)
    {
        Text = $"{stampKey} - pictures";
        captionLabel.Text = $"{reason} Showing an image search for \"{searchWords}\" instead - other people's photos, so check the picture really is {stampKey}.";
        SetLink("", "");
        await webView.EnsureCoreWebView2Async(environment);
        OpenLinksOutside();
        webView.CoreWebView2.Navigate(address.AbsoluteUri);
        webView.Visible = true;
    }

    private void SetLink(string text, string pageUrl)
    {
        _pageUrl = pageUrl;
        sourceLink.Text = text;
        sourceLink.Visible = text.Length > 0;
    }

    /// <summary>Links that would open a new window (the picture's link to the dealer) go to the user's own browser instead.</summary>
    private void OpenLinksOutside()
    {
        if (_opensLinksOutside) return;
        _opensLinksOutside = true;
        webView.CoreWebView2.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            OpenInBrowser(e.Uri);
        };
    }

    private void sourceLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) => OpenInBrowser(_pageUrl);

    private void OpenInBrowser(string address)
    {
        if (!SearchUrlBuilder.IsHttpUrl(address, out var uri)) return;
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
