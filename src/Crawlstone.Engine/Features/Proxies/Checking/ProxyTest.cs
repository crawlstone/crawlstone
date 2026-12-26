namespace Crawlstone.Engine.Features.Proxies.Checking;

/// <summary>
/// What a test of a proxy found.
/// </summary>
/// <param name="Outcome">How the test ended.</param>
/// <param name="Message">What happened, shown to members, with no credentials.</param>
/// <param name="Duration">How long the test took.</param>
public sealed record ProxyTest(ProxyTestOutcome Outcome, string Message, TimeSpan Duration);
