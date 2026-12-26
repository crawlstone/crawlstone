namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// A news article a search found.
/// </summary>
public sealed record CompatNewsHit : CompatPageHit
{
    /// <summary>
    /// The text the provider shows under the title, <c>null</c> when it told none.
    /// </summary>
    public string? Snippet { get; init; }

    /// <summary>
    /// An ISO date or the provider's text for it, <c>null</c> for none.
    /// </summary>
    public string? Date { get; init; }

    /// <summary>
    /// The address of the article's picture, <c>null</c> for none.
    /// </summary>
    public string? ImageUrl { get; init; }
}
