using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Mapping;

/// <summary>
/// What a map request asks for: the pages of the site at an address.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MapRequest
{
    /// <summary>
    /// Address of the site to map.
    /// </summary>
    public required Uri Url { get; init; }

    /// <summary>
    /// Words that put the pages that fit them first; no page is left out, <c>null</c> keeps the order found.
    /// </summary>
    public string? Search { get; init; }

    /// <summary>
    /// Whether the sitemaps of the site are read besides its other sources, not at all, or alone.
    /// </summary>
    public SitemapMode Sitemap { get; init; }

    /// <summary>
    /// Whether pages on subdomains of the site count.
    /// </summary>
    public bool IncludeSubdomains { get; init; } = true;

    /// <summary>
    /// Whether the query is dropped from each address, so pages that differ only there count once.
    /// </summary>
    public bool IgnoreQueryParameters { get; init; } = true;

    /// <summary>
    /// The most pages to return.
    /// </summary>
    public int Limit { get; init; } = 5_000;

    /// <summary>
    /// Time for the whole map, in milliseconds; what is found by then is returned.
    /// </summary>
    public int TimeoutMs { get; init; } = 60_000;

    /// <summary>
    /// Whether cached sitemaps, a cached start page and lately scraped pages count.
    /// </summary>
    public bool UseCache { get; init; } = true;
}
