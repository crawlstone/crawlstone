namespace Crawlstone.Engine.Content.Options;

/// <summary>
/// What the markdown of a page has, while its other parts have everything.
/// </summary>
public sealed record MarkdownOptions
{
    /// <summary>
    /// Whether links stay links, or become their text.
    /// </summary>
    public bool IncludeLinks { get; init; } = true;

    /// <summary>
    /// Whether images are written, or left out.
    /// </summary>
    public bool IncludeImages { get; init; } = true;
}
