using Crawlstone.Engine.ApiKeys.Projections;

namespace Crawlstone.Engine.ApiKeys.Usage;

/// <summary>
/// A key with its use, which is up to <see cref="ApiKeyUsageWriter.Interval"/> old.
/// </summary>
/// <param name="Key">The key.</param>
/// <param name="LastUsedAt">When the key was last used, <c>null</c> when never.</param>
/// <param name="Requests">How often the key was used.</param>
public sealed record ApiKeyOverview(ApiKey Key, DateTimeOffset? LastUsedAt, long Requests);
