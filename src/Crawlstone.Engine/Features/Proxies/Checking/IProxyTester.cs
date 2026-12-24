namespace Crawlstone.Engine.Features.Proxies.Checking;

/// <summary>
/// Fetches a page through one proxy, as Crawlstone fetches pages; never throws for what the proxy does.
/// </summary>
public interface IProxyTester
{
    Task<ProxyTest> TestAsync(ProxyEndpoint proxy, Uri page, CancellationToken cancellationToken);
}
