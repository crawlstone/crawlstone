namespace Crawlstone.Engine.Features.Proxies.Health;

/// <summary>
/// The uses of a proxy that ended in one hour.
/// </summary>
/// <param name="Start">The start of the hour.</param>
/// <param name="Successes">How many uses succeeded.</param>
/// <param name="Failures">How many uses failed.</param>
public sealed record ProxyHour(DateTimeOffset Start, int Successes, int Failures);
