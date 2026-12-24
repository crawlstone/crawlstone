namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>A new key. Without a limit of its own the setting applies, without an end it works until revoked.</summary>
public sealed record ApiKeyIssued(
    string Name,
    string Hash,
    string LastFour,
    int? RequestsPerMinute,
    DateTimeOffset? ExpiresAt
);
