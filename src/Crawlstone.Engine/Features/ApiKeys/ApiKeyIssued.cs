namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// A new key was issued.
/// </summary>
/// <param name="Name">The name of the key.</param>
/// <param name="Hash">The hash of its secret.</param>
/// <param name="LastFour">The last four characters of its secret.</param>
/// <param name="RequestsPerMinute">The key's own limit, <c>null</c> where the setting applies.</param>
/// <param name="ExpiresAt">When the key ends, <c>null</c> when it works until revoked.</param>
public sealed record ApiKeyIssued(
    string Name,
    string Hash,
    string LastFour,
    int? RequestsPerMinute,
    DateTimeOffset? ExpiresAt
);
