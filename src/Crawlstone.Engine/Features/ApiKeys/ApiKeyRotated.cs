namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// A key got a new secret.
/// </summary>
/// <param name="Hash">The hash of the new secret.</param>
/// <param name="LastFour">The last four characters of the new secret.</param>
/// <param name="OldExpiresAt">When the old secret stops, <c>null</c> when it stopped at once.</param>
public sealed record ApiKeyRotated(string Hash, string LastFour, DateTimeOffset? OldExpiresAt);
