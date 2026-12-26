using Crawlstone.Engine.Search.Options;

namespace Crawlstone.Engine.Search.Results;

/// <summary>
/// The hits of a search by source.
/// </summary>
public sealed record SearchResult
{
    /// <summary>
    /// The web pages found.
    /// </summary>
    public IReadOnlyList<WebHit> Web { get; init; } = [];

    /// <summary>
    /// The news found.
    /// </summary>
    public IReadOnlyList<NewsHit> News { get; init; } = [];

    /// <summary>
    /// The images found.
    /// </summary>
    public IReadOnlyList<ImageHit> Images { get; init; } = [];

    /// <summary>
    /// The provider that answered, for the first source that got an answer.
    /// </summary>
    public required SearchProviderKind Provider { get; init; }

    /// <summary>
    /// What the caller should know about the search, a sentence each.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
