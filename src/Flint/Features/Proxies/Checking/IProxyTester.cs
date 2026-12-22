namespace Flint.Features.Proxies.Checking;

/// <summary>Fetches a page through one proxy, as Flint fetches pages; never throws for what the proxy does.</summary>
public interface IProxyTester
{
    Task<ProxyTest> TestAsync(ProxyEndpoint proxy, Uri page, CancellationToken cancellationToken);
}
