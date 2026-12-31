using Crawlstone.Engine.Proxies;

namespace Crawlstone.Tests.Components.Playground.Support;

public sealed class StubProxyPresence : IProxyPresence
{
    public bool HasProxies { get; set; } = true;

    public Task<bool> HasProxiesAsync(CancellationToken cancellationToken) => Task.FromResult(HasProxies);
}
