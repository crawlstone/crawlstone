using Crawlstone.Engine.ApiKeys.Secrets;
using Crawlstone.Engine.Infrastructure.Security.Authentication;

namespace Crawlstone.Engine.ApiKeys.Projections;

/// <summary>
/// A key as it is stored: hashes, never a secret.
/// </summary>
/// <param name="Id">The id of the key.</param>
/// <param name="Name">The name a member gave the key.</param>
/// <param name="Hash">The hash of the secret.</param>
/// <param name="LastFour">The last four characters of the secret, to tell keys apart.</param>
/// <param name="PreviousHash">The hash of the secret a rotation replaced, <c>null</c> without one.</param>
/// <param name="PreviousExpiresAt">When the replaced secret stops, <c>null</c> without one.</param>
/// <param name="RequestsPerMinute">The key's own limit, <c>null</c> where the setting applies.</param>
/// <param name="ExpiresAt">When the key ends, <c>null</c> when it works until revoked.</param>
/// <param name="RevokedAt">When the key was revoked, <c>null</c> while it was not.</param>
/// <param name="CreatedAt">When the key was issued.</param>
/// <param name="CreatedBy">Who issued the key, <c>null</c> when nobody is named.</param>
public sealed record ApiKey(
    Guid Id,
    string Name,
    string Hash,
    string LastFour,
    string? PreviousHash,
    DateTimeOffset? PreviousExpiresAt,
    int? RequestsPerMinute,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? RevokedAt,
    DateTimeOffset CreatedAt,
    string? CreatedBy
)
{
    /// <summary>
    /// Whether the key is neither revoked nor expired at <c>now</c>.
    /// </summary>
    public bool IsActiveAt(DateTimeOffset now) => RevokedAt is null && !HasPassed(ExpiresAt, now);

    /// <summary>
    /// The key as this secret presents it, or <c>null</c> when the secret is not this key's or no longer valid.
    /// </summary>
    public PresentedKey? Open(ApiKeySecret secret, DateTimeOffset now)
    {
        if (!IsActiveAt(now)) return null;
        if (secret.Matches(Hash)) return Presented(secret, ExpiresAt);

        return IsPrevious(secret) && !HasPassed(PreviousExpiresAt, now)
            ? Presented(secret, PreviousExpiresAt)
            : null;
    }

    private bool IsPrevious(ApiKeySecret secret) => PreviousHash is { } previous && secret.Matches(previous);

    private PresentedKey Presented(ApiKeySecret secret, DateTimeOffset? expiresAt) =>
        new(
            Id: Id,
            Name: Name,
            LastFour: secret.LastFour,
            RequestsPerMinute: RequestsPerMinute,
            ExpiresAt: expiresAt);

    private static bool HasPassed(DateTimeOffset? end, DateTimeOffset now) => end <= now;
}
