namespace Flint.Features.Content;

/// <summary>What a page says about itself.</summary>
public sealed record PageMetadata
{
    public string? Title { get; init; }

    public string? Description { get; init; }

    public string? Language { get; init; }

    public string? CanonicalUrl { get; init; }

    public IReadOnlyDictionary<string, string> OpenGraph { get; init; } = new Dictionary<string, string>();

    public IReadOnlyDictionary<string, string> Meta { get; init; } = new Dictionary<string, string>();
}
