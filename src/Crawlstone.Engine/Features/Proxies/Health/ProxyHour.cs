namespace Crawlstone.Engine.Features.Proxies.Health;

/// <summary>What became of the uses of a proxy that ended in one hour.</summary>
public sealed record ProxyHour(DateTimeOffset Start, int Successes, int Failures);
