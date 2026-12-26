using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Scraping.Caching;

/// <summary>
/// A page as it was fetched, before any format was made of it.
/// </summary>
public sealed record CachedPage
{
    /// <summary>
    /// Hash of the address, mobile, country and languages (<c>PageQuery.CacheId</c>).
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The address that was fetched, without the parts the key leaves out.
    /// </summary>
    public required Uri Url { get; init; }

    /// <summary>
    /// The address of the page after redirects.
    /// </summary>
    public required Uri FinalUrl { get; init; }

    /// <summary>
    /// The HTTP status the site answered with.
    /// </summary>
    public required int StatusCode { get; init; }

    /// <summary>
    /// The content type the site declared, <c>null</c> when it declared none.
    /// </summary>
    public string? ContentType { get; init; }

    /// <summary>
    /// The name of the charset the site declared, <c>null</c> when it declared none.
    /// </summary>
    public string? Encoding { get; init; }

    /// <summary>
    /// The way that brought the page.
    /// </summary>
    public required FetchRung Rung { get; init; }

    /// <summary>
    /// Whether a browser rendered the page.
    /// </summary>
    public required bool IsRendered { get; init; }

    /// <summary>
    /// How long the request had the browser wait, in milliseconds; without meaning on an HTTP rung.
    /// </summary>
    public long WaitedMs { get; init; }

    /// <summary>
    /// The CSS selector the browser waited for, <c>null</c> for none.
    /// </summary>
    public string? WaitedForSelector { get; init; }

    /// <summary>
    /// Whether the browser blocked ads.
    /// </summary>
    public bool BlocksAds { get; init; }

    /// <summary>
    /// When the page was fetched.
    /// </summary>
    public required DateTimeOffset FetchedAt { get; init; }

    /// <summary>
    /// When the entry is deleted.
    /// </summary>
    public required DateTimeOffset ExpiresAt { get; init; }

    /// <summary>
    /// The token of the blob that holds the body.
    /// </summary>
    public required string BodyBlob { get; init; }

    /// <summary>
    /// What the fetch had to tell about the page, told again with it.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>
    /// The response headers that describe the page.
    /// Cookies and ids of one visitor are left out.
    /// </summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();
}
