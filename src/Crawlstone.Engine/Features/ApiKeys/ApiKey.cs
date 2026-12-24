using Crawlstone.Engine.Infrastructure.Authentication;

namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>A key as it is stored: hashes, never a secret. `Previous…` is the secret a rotation replaced.</summary>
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
    public bool IsActiveAt(DateTimeOffset now) => RevokedAt is null && !HasPassed(ExpiresAt, now);

    /// <summary>What the secret opens now, or null when it is not one of this key's or no longer valid.</summary>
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
