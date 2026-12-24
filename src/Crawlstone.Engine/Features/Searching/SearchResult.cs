namespace Crawlstone.Engine.Features.Searching;

/// <summary>The hits of a search by source.</summary>
public sealed record SearchResult
{
    public IReadOnlyList<WebHit> Web { get; init; } = [];

    public IReadOnlyList<NewsHit> News { get; init; } = [];

    public IReadOnlyList<ImageHit> Images { get; init; } = [];

    public required SearchProviderKind Provider { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
