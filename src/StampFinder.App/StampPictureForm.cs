using Microsoft.Web.WebView2.Core;

namespace StampFinder.App;

/// <summary>
/// Pop-up that shows pictures of one stamp by loading the configured picture page (an image
/// search by default) in the built-in browser. UI thread only.
/// </summary>
public partial class StampPictureForm : Form
{
    public StampPictureForm()
    {
        InitializeComponent();
    }

    public async Task ShowStampAsync(string stampKey, string searchWords, Uri address, CoreWebView2Environment environment)
    {
        Text = $"{stampKey} - pictures";
        hintLabel.Text = $"Image search for \"{searchWords}\". These are other people's photos, so check that the picture really is {stampKey}.";
        await webView.EnsureCoreWebView2Async(environment);
        webView.CoreWebView2.Navigate(address.AbsoluteUri);
    }
}
