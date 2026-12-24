namespace Crawlstone.Engine.Features.Fetching.Robots;

/// <summary>What a site's robots.txt said, or why it couldn't be asked, until it is asked again.</summary>
public sealed record RobotsEntry
{
    // The origin, apart for answers that came without a check of the certificate
    public required string Id { get; init; }

    public string Content { get; init; } = "";

    // Set when nothing may be fetched, since the file could not be read; such an entry is not stored
    public string? Failure { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }
}
