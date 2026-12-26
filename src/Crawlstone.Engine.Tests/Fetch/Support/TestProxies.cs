using System.Collections.Concurrent;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Proxies.Selection;

namespace Crawlstone.Engine.Tests.Fetch.Support;

// The proxies a test gives a host, in the order they are picked
internal sealed class TestProxies : IEgressProxies
{
    private readonly ConcurrentDictionary<string, EgressProxy[]> _ofHosts = new();

    private readonly ConcurrentQueue<(string Host, ProxyOutcome Outcome)> _reports = new();

    private int _picks;

    public int Picks => _picks;

    public void Add(string host, params Uri[] addresses) =>
        _ofHosts[host] = [.. addresses.Select(address => EgressProxies.At(address))];

    public IReadOnlyList<ProxyOutcome> OutcomesOf(string host) =>
        [.. _reports.Where(report => report.Host == host).Select(report => report.Outcome)];

    public ProxyUse UseFor(ProxyUse asked) => asked;

    public Task<EgressProxy?> PickAsync(
        FetchRequest request, IReadOnlyList<EgressProxy> tried, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _picks);

        return Task.FromResult(_ofHosts.GetValueOrDefault(request.Url.Host, []).Except(tried).FirstOrDefault());
    }

    // Nobody asks how many run
    public IDisposable Enter(EgressProxy proxy) => new CancellationTokenSource();

    public Task ReportAsync(
        EgressProxy proxy, Uri url, ProxyOutcome outcome, string? error, CancellationToken cancellationToken)
    {
        _reports.Enqueue((url.Host, outcome));
        return Task.CompletedTask;
    }
}
