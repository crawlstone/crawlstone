using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Addresses;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Politeness;
using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Proxies.Options;
using Crawlstone.Engine.Tests.Testing.Options;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Fetch.Support;

// The network path without a host or a database, for ways out that differ per test
public abstract class NetworkTestBase : UnitTestBase, IAsyncLifetime
{
    private readonly List<IDisposable> _opened = [];

    protected TestSite Site { get; } = new();

    protected FixedOptions<FetchingOptions> Options { get; } = new(new FetchingOptions
    {
        HostDelayMs = 0,
        AllowedPrivateHosts = [.. SiteHosts.All]
    });

    // Without a test page, as the tests with a host
    protected FixedOptions<ProxiesOptions> ProxyOptions { get; } = new(new ProxiesOptions
    {
        TestUrl = ""
    });

    protected ProxyTestability Testability => field ??= new ProxyTestability(ProxyOptions, TestabilityClock);

    protected virtual TimeProvider TestabilityClock => TimeProvider.System;

    protected FetchingTestData Pages => Data.Of<FetchingTestData>();

    public virtual async ValueTask InitializeAsync() => await Site.StartAsync();

    internal HttpEgressPool PoolBehind(EgressNetwork network, NetworkClock clock)
    {
        var pool = new HttpEgressPool(network, clock, Options);
        _opened.Add(pool);

        return pool;
    }

    internal RedirectFollower FollowerBehind(Uri? systemProxy, NetworkClock? clock = null)
    {
        clock ??= new NetworkClock(TimeProvider.System);
        var gate = new HostGate(clock, Options);
        _opened.Add(gate);

        var network = NetworkBehind(systemProxy, clock);
        var exchange = new HttpExchange(
            pool: PoolBehind(network, clock),
            network: network,
            headers: new RequestHeaders(Options),
            bodies: new BodyReader(clock),
            gate: gate,
            retryAfter: new RetryAfter(clock),
            clock: clock);

        return new RedirectFollower(network, exchange);
    }

    internal static HttpVisit VisitTo(Uri url, Egress? egress = null) =>
        new(url, egress ?? Egress.Direct, new BodyLimit(1024 * 1024));

    internal static Task<IDisposable?> EnterFreely(Uri url, bool isNewOrigin, CancellationToken cancellationToken) =>
        Task.FromResult<IDisposable?>(null);

    internal EgressNetwork NetworkBehind(Uri? systemProxy, NetworkClock clock)
    {
        var egress = new FixedOptions<EgressOptions>(new EgressOptions
        {
            SystemProxy = systemProxy?.AbsoluteUri
        });

        var guard = new AddressGuard(Site.Resolver, new FixedMachine(), Options);

        return new EgressNetwork(guard, clock, egress, Options, Testability);
    }

    public virtual async ValueTask DisposeAsync()
    {
        _opened.ForEach(opened => opened.Dispose());
        await Site.DisposeAsync();
    }
}
