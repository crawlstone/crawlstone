namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// A way to get a page, from the cheapest up.
/// </summary>
public enum FetchRung
{
    /// <summary>
    /// A plain HTTP request.
    /// </summary>
    Http,
    /// <summary>
    /// A browser.
    /// </summary>
    Browser,
    /// <summary>
    /// A plain HTTP request through a proxy of the pool.
    /// </summary>
    ProxyHttp,
    /// <summary>
    /// A browser through a proxy of the pool.
    /// </summary>
    ProxyBrowser
}
