using System.Text.Json;

namespace Crawlstone.Engine.Features.Content;

/// <summary>What a page says about itself; each value trimmed and cut at 2,000 characters.</summary>
public sealed record PageMetadata
{
    public string? Title { get; init; }

    public string? Description { get; init; }

    public string? Language { get; init; }

    public string? Keywords { get; init; }

    public string? Robots { get; init; }

    public string? CanonicalUrl { get; init; }

    public string? Author { get; init; }

    public string? PublishedAt { get; init; }

    public string? ModifiedAt { get; init; }

    public string? SiteName { get; init; }

    public string? Favicon { get; init; }

    // Keyed by the whole property, such as `og:title`
    public IReadOnlyDictionary<string, string> OpenGraph { get; init; } = new Dictionary<string, string>();

    public IReadOnlyDictionary<string, string> Twitter { get; init; } = new Dictionary<string, string>();

    // Every other meta tag; a repeated name holds each of its values
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Meta { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();

    public IReadOnlyList<JsonElement> JsonLd { get; init; } = [];

    // Documents only
    public int? PageCount { get; init; }

    public string? CreatedAt { get; init; }
}
