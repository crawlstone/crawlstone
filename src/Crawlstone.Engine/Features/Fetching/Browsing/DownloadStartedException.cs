namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>The address holds a file rather than a page, which the HTTP rung reads with the page's cookies.</summary>
internal sealed class DownloadStartedException(Uri url, string? cookies)
    : Exception("The address holds a file, not a page")
{
    public Uri Url => url;

    public string? Cookies => cookies;
}
