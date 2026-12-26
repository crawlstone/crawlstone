namespace Crawlstone.Engine.Features.Fetching.Robots;

/// <summary>
/// What a site's robots.txt said, or why it couldn't be asked, until it is asked again.
/// </summary>
public sealed record RobotsEntry
{
    /// <summary>
    /// The site's origin, kept apart for answers fetched without a certificate check.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The text of <c>robots.txt</c>, empty when the site has none.
    /// </summary>
    public string Content { get; init; } = "";

    /// <summary>
    /// Why the file could not be read, so nothing may be fetched; <c>null</c> when it was.
    /// An entry with a failure is not stored.
    /// </summary>
    public string? Failure { get; init; }

    /// <summary>
    /// When the file is asked for again.
    /// </summary>
    public DateTimeOffset ExpiresAt { get; init; }
}
