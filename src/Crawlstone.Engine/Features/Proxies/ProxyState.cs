using Crawlstone.Engine.Features.Proxies.Health;

namespace Crawlstone.Engine.Features.Proxies;

/// <summary>
/// A proxy with its health.
/// </summary>
/// <param name="Proxy">The stored proxy.</param>
/// <param name="Health">How it does, <c>null</c> while nothing was recorded for it.</param>
public sealed record ProxyState(ProxyEndpoint Proxy, ProxyHealth? Health)
{
    /// <summary>
    /// Whether pages may go through it: enabled and not resting.
    /// </summary>
    public bool IsAvailable => Proxy.Enabled && Health?.IsResting is not true;
}
