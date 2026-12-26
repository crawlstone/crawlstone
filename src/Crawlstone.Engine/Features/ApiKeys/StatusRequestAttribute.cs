namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// Marks an endpoint that tells how a job is doing, counted against <c>Limits:StatusRequestsPerMinute</c>.
/// </summary>
// Not against the key's own limit, since clients poll it
[AttributeUsage(AttributeTargets.Method)]
public sealed class StatusRequestAttribute : Attribute;
