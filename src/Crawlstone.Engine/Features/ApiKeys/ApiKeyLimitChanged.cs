namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// The limit of requests per minute of a key changed.
/// </summary>
/// <param name="OldLimit">The limit before, <c>null</c> where the setting applied.</param>
/// <param name="NewLimit">The limit from now on, <c>null</c> where the setting applies.</param>
public sealed record ApiKeyLimitChanged(int? OldLimit, int? NewLimit);
