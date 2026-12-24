namespace Crawlstone.Engine.Features.Proxies.Health;

/// <summary>The last test of a proxy, for the dashboard; the message names no credentials.</summary>
public sealed record ProxyCheck(DateTimeOffset At, bool? Passed, string Message, TimeSpan Duration);
