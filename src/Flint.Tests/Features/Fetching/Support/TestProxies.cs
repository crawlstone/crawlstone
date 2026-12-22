using System.Collections.Concurrent;
using Flint.Features.Fetching;

namespace Flint.Tests.Features.Fetching.Support;

// The proxies a test gives a host, in the order they are picked
internal sealed class TestProxies : IEgressProxies
{
    private readonly ConcurrentDictionary<string, EgressProxy[]> _ofHosts = new();

    public void Add(string host, params Uri[] addresses) =>
        _ofHosts[host] = [.. addresses.Select(address => new EgressProxy(address, null, null))];

    public Task<EgressProxy?> PickAsync(
        FetchRequest request, IReadOnlyList<EgressProxy> tried, CancellationToken cancellationToken) =>
        Task.FromResult(_ofHosts.GetValueOrDefault(request.Url.Host, []).Except(tried).FirstOrDefault());
}
