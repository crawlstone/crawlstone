namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>A new secret for the key. The old one works until `OldExpiresAt`; null when it stopped at once.</summary>
public sealed record ApiKeyRotated(string Hash, string LastFour, DateTimeOffset? OldExpiresAt);
