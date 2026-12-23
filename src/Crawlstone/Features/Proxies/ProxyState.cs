using Crawlstone.Features.Proxies.Health;

namespace Crawlstone.Features.Proxies;

/// <summary>A proxy with its health; one that was never used has none yet.</summary>
public sealed record ProxyState(ProxyEndpoint Proxy, ProxyHealth? Health)
{
    public bool IsAvailable => Proxy.Enabled && Health?.IsResting is not true;
}
