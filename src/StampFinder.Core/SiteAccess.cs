namespace StampFinder.Core;

/// <summary>The ways of reading a website that are available in this run of the app.</summary>
public sealed class SiteAccess
{
    public SiteAccess(IPageFetcher http, IPageFetcher? browser = null, EbayClient? ebay = null, HipStampClient? hipStamp = null)
    {
        HipStamp = hipStamp;
        Http = http;
        Browser = browser;
        Ebay = ebay;
    }

    public IPageFetcher Http { get; }
    public IPageFetcher? Browser { get; }
    public EbayClient? Ebay { get; }
    public HipStampClient? HipStamp { get; }

    public IPageFetcher? FetcherFor(AccessMode mode) => mode switch
    {
        AccessMode.Http => Http,
        AccessMode.Browser => Browser,
        _ => null,
    };
}
