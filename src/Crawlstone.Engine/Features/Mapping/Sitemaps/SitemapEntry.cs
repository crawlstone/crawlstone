namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

/// <summary>
/// A cached sitemap as it was fetched.
/// </summary>
public sealed record SitemapEntry
{
    /// <summary>
    /// Hash of the address of the sitemap, which can be longer than an index takes.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Address after redirects, which relative addresses in the sitemap refer to.
    /// </summary>
    public required Uri FinalUrl { get; init; }

    /// <summary>
    /// Id of the blob that holds the gzip-packed body.
    /// </summary>
    public required string BodyBlob { get; init; }

    /// <summary>
    /// When the entry is no longer used and may be deleted.
    /// </summary>
    public required DateTimeOffset ExpiresAt { get; init; }
}
