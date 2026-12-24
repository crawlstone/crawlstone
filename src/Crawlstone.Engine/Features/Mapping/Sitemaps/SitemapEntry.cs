namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

/// <summary>A sitemap as it was fetched; its body is a blob.</summary>
public sealed record SitemapEntry
{
    // The hash of its address, which can be longer than an index takes
    public required string Id { get; init; }

    // Where it was in the end, since what it lists can be relative to that
    public required Uri FinalUrl { get; init; }

    public required string BodyBlob { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}
