using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Mapping;

/// <summary>URL discovery below one address.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MapRequest
{
    public required Uri Url { get; init; }

    public string? Search { get; init; }

    public SitemapMode Sitemap { get; init; }

    public bool IncludeSubdomains { get; init; } = true;

    public bool IgnoreQueryParameters { get; init; } = true;

    public int Limit { get; init; } = 5_000;

    public int TimeoutMs { get; init; } = 60_000;

    public bool UseCache { get; init; } = true;
}
