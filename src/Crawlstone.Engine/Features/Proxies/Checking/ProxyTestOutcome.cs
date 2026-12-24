namespace Crawlstone.Engine.Features.Proxies.Checking;

public enum ProxyTestOutcome
{
    Passed,
    Failed,
    WrongPassword,

    // The test page itself could not be reached, so the proxy may be fine
    Unknown
}
