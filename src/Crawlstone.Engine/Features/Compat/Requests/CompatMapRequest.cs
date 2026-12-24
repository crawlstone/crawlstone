using System.Text.Json;
using System.Text.Json.Serialization;
using Crawlstone.Engine.Features.Mapping;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>The body of POST `/v2/map`. What is null was not sent.</summary>
internal sealed record CompatMapRequest
{
    public string? Url { get; init; }

    public string? Search { get; init; }

    public SitemapMode? Sitemap { get; init; }

    public bool? IncludeSubdomains { get; init; }

    public bool? IgnoreQueryParameters { get; init; }

    public bool? IgnoreCache { get; init; }

    public int? Limit { get; init; }

    public int? Timeout { get; init; }

    // What Crawlstone has no field for
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Others { get; init; } = [];
}
