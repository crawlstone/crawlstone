namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>Requests per minute; null where the setting applies.</summary>
public sealed record ApiKeyLimitChanged(int? OldLimit, int? NewLimit);
