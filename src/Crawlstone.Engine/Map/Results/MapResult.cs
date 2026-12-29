namespace Crawlstone.Engine.Map.Results;

/// <summary>
/// The answer to a map request.
/// </summary>
/// <param name="Links">The pages found, at most the requested limit; those that fit the search come first.</param>
/// <param name="Warnings">Sentences for the caller about pages that may be missing.</param>
public sealed record MapResult(IReadOnlyList<MapLink> Links, IReadOnlyList<string> Warnings)
{
    // Whether a sitemap listed an address, of whatever site; `null` when none was read. Only `/v2` tells it
    internal bool? SitemapFound { get; init; }
}
