namespace Crawlstone.Engine.Infrastructure.Authentication;

/// <summary>
/// The key a request came with. `LastFour` and `ExpiresAt` are those of the secret it sent, which after a rotation may
/// be the old one; without `RequestsPerMinute` the setting applies.
/// </summary>
public sealed record PresentedKey(
    Guid Id,
    string Name,
    string LastFour,
    int? RequestsPerMinute,
    DateTimeOffset? ExpiresAt
);
