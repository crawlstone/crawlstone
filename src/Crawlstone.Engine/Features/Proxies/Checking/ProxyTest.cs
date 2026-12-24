namespace Crawlstone.Engine.Features.Proxies.Checking;

/// <summary>What a test found. The message is shown to members and names no credentials.</summary>
public sealed record ProxyTest(ProxyTestOutcome Outcome, string Message, TimeSpan Duration);
