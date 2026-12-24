namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>A key with its use, which is up to `ApiKeyUsageWriter.Interval` old.</summary>
public sealed record ApiKeyOverview(ApiKey Key, DateTimeOffset? LastUsedAt, long Requests);
