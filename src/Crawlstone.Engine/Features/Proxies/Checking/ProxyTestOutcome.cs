namespace Crawlstone.Engine.Features.Proxies.Checking;

/// <summary>
/// How a test of a proxy ended.
/// </summary>
public enum ProxyTestOutcome
{
    /// <summary>
    /// The test page arrived through the proxy.
    /// </summary>
    Passed,
    /// <summary>
    /// The proxy did not deliver the test page.
    /// </summary>
    Failed,
    /// <summary>
    /// The proxy refused its user name or password.
    /// </summary>
    WrongPassword,

    /// <summary>
    /// The test page itself could not be reached, so the proxy may be fine.
    /// </summary>
    Unknown
}
