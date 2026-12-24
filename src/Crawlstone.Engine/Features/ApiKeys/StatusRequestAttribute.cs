namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// Marks an endpoint that tells how a job is doing: it counts against `Limits:StatusRequestsPerMinute`, not against
/// the key's own limit, since clients poll it.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class StatusRequestAttribute : Attribute;
