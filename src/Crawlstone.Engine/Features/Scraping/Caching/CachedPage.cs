using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Scraping.Caching;

/// <summary>A page as it was fetched, before any format was made of it; its body is a blob.</summary>
public sealed record CachedPage
{
    // The page's key (PageQuery.CacheId)
    public required string Id { get; init; }

    public required Uri Url { get; init; }

    public required Uri FinalUrl { get; init; }

    public required int StatusCode { get; init; }

    public string? ContentType { get; init; }

    // The charset the site declared, by name
    public string? Encoding { get; init; }

    public required FetchRung Rung { get; init; }

    public required bool IsRendered { get; init; }

    // How the browser got it, which decides whom it satisfies; without meaning on an HTTP rung
    public long WaitedMs { get; init; }

    public string? WaitedForSelector { get; init; }

    public bool BlocksAds { get; init; }

    public required DateTimeOffset FetchedAt { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public required string BodyBlob { get; init; }

    // What the fetch had to tell about the page, told again with it
    public IReadOnlyList<string> Warnings { get; init; } = [];

    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();
}
