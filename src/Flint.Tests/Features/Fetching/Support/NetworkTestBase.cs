using Flint.Features.Fetching;
using Flint.Features.Fetching.Addresses;
using Flint.Features.Fetching.Http;
using Flint.Features.Fetching.Politeness;
using Flint.Tests.Testing.Options;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Features.Fetching.Support;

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

    protected FetchingTestData Pages => Data.Of<FetchingTestData>();

    public virtual async ValueTask InitializeAsync() => await Site.StartAsync();

    internal HttpEgressPool PoolBehind(Uri? systemProxy, NetworkClock clock)
    {
        var pool = new HttpEgressPool(NetworkBehind(systemProxy), clock, Options);
        _opened.Add(pool);

        return pool;
    }

    internal RedirectFollower FollowerBehind(Uri? systemProxy)
    {
        var clock = new NetworkClock(TimeProvider.System);
        var gate = new HostGate(clock, Options);
        _opened.Add(gate);

        var exchange = new HttpExchange(
            pool: PoolBehind(systemProxy, clock),
            headers: new RequestHeaders(Options),
            bodies: new BodyReader(clock),
            gate: gate,
            retryAfter: new RetryAfter(clock));

        return new RedirectFollower(NetworkBehind(systemProxy), exchange);
    }

    internal static HttpVisit VisitTo(Uri url, Egress? egress = null) =>
        new(url, egress ?? Egress.Direct, new BodyLimit(1024 * 1024));

    internal static Task<IDisposable?> EnterFreely(Uri url, bool isNewOrigin, CancellationToken cancellationToken) =>
        Task.FromResult<IDisposable?>(null);

    internal EgressNetwork NetworkBehind(Uri? systemProxy)
    {
        var egress = new FixedOptions<EgressOptions>(new EgressOptions
        {
            SystemProxy = systemProxy?.AbsoluteUri
        });

        var guard = new AddressGuard(Site.Resolver, new FixedMachine(), Options);

        return new EgressNetwork(guard, egress);
    }

    public virtual async ValueTask DisposeAsync()
    {
        _opened.ForEach(opened => opened.Dispose());
        await Site.DisposeAsync();
    }
}
