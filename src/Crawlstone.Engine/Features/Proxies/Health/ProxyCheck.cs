namespace Crawlstone.Engine.Features.Proxies.Health;

/// <summary>
/// The last test of a proxy, for the dashboard.
/// </summary>
/// <param name="At">When the test ended.</param>
/// <param name="Passed">Whether it passed, <c>null</c> when the test page could not be reached.</param>
/// <param name="Message">What happened, with no credentials.</param>
/// <param name="Duration">How long the test took.</param>
public sealed record ProxyCheck(DateTimeOffset At, bool? Passed, string Message, TimeSpan Duration);
