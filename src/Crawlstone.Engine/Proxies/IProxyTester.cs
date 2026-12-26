using Crawlstone.Engine.Proxies.Checks;
using Crawlstone.Engine.Proxies.ValueObjects;

namespace Crawlstone.Engine.Proxies;

/// <summary>
/// Fetches a page through one proxy, as Crawlstone fetches pages.
/// It never throws for what the proxy does.
/// </summary>
public interface IProxyTester
{
    /// <summary>
    /// Fetches the page through the proxy and reports what happened.
    /// </summary>
    /// <param name="proxy">The proxy to test.</param>
    /// <param name="page">The test page to fetch.</param>
    /// <param name="cancellationToken">Cancels the test.</param>
    Task<ProxyTest> TestAsync(ProxyEndpoint proxy, Uri page, CancellationToken cancellationToken);
}
