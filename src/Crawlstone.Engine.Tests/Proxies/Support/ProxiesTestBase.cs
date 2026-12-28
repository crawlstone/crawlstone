using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Proxies.Health;
using Crawlstone.Engine.Proxies.Options;
using Crawlstone.Engine.Proxies.Selection;
using Crawlstone.Engine.Proxies.Storage;
using Crawlstone.Engine.Proxies.ValueObjects;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Proxies.Support;

[Collection(nameof(ProxiesTestCollection))]
public abstract class ProxiesTestBase(ProxiesFixture fixture) : TestBase(fixture), IAsyncLifetime
{
    protected ProxyTestData Proxy => Data.Of<ProxyTestData>();

    protected Caller Member => new(CallerKind.User, null, Proxy.Member);

    protected TestSite Site => fixture.Site;

    protected SiteHost TestPage => fixture.TestPage;

    protected FullLog Logs => fixture.Logs;

    protected DateTimeOffset Now => fixture.Clock.GetUtcNow();

    protected ProxiesOptions Settings => Service<IOptionsMonitor<ProxiesOptions>>().CurrentValue;

    protected ProxyAdministration Proxies => Service<ProxyAdministration>();

    protected ProxyAdministration OtherProxies => Of<ProxyAdministration>(fixture.Other);

    protected ProxyPool Pool => Service<ProxyPool>();

    protected ProxyPool OtherPool => Of<ProxyPool>(fixture.Other);

    // Each test starts without a proxy, and without a test page that would rest made-up ones in the background
    public virtual async ValueTask InitializeAsync()
    {
        Settings.TestUrl = "";
        Settings.Use = ProxyPolicy.Blocked;
        Settings.FailuresToRest = 3;
        await WipeAsync<ProxyEndpoint>();
        await WipeAsync<ProxyHealth>();
        await WipeAsync<ProxyHostRest>();
        Service<ProxyCatalog>().Invalidate();
        OtherService<ProxyCatalog>().Invalidate();
    }

    protected void SetTestPage() => Settings.TestUrl = TestPage.Url("/ip").AbsoluteUri;

    protected T Service<T>() where T : notnull => Of<T>(Host);

    protected T OtherService<T>() where T : notnull => Of<T>(fixture.Other);

    // One that is on the loopback address, so its tests end at once
    protected static ProxyDetails DetailsOf(Uri address) =>
        new(Enum.Parse<ProxyScheme>(address.Scheme, ignoreCase: true), address.Host, address.Port);

    protected Task<Guid> AddAsync(ProxyDetails proxy) => Proxies.AddAsync(proxy, Member, Ct);

    // As somebody who has seen the proxy the way it is
    protected async Task ChangeAsync(Guid id, ProxyDetails proxy)
    {
        var seen = await StateOfAsync(id);
        await Proxies.ChangeAsync(seen.Proxy, proxy, Member, Ct);
    }

    protected async Task<ProxyState> StateOfAsync(Guid id)
    {
        await Service<ProxyHealthWriter>().FlushAsync(Ct);
        Service<ProxyCatalog>().Invalidate();
        var states = await Proxies.ListAsync(Ct);

        return states.Single(state => state.Proxy.Id == id);
    }

    protected Task<ProxyEndpoint?> PickAsync(params Guid[] excluded) => PickAsync(Pool, excluded);

    protected Task<ProxyEndpoint?> PickAsync(ProxyPool pool, params Guid[] excluded) =>
        pool.PickAsync(new ProxyWish(Proxy.Host, null, excluded), Ct);

    protected Task ReportAsync(ProxyPool pool, Guid id, ProxyOutcome outcome, string? host = null) =>
        pool.ReportAsync(id, host ?? Proxy.Host, outcome, "The proxy refused the connection or can't be reached", Ct);

    protected async Task FailAsync(Guid id, int times)
    {
        for (var time = 0; time < times; time++)
        {
            await ReportAsync(Pool, id, ProxyOutcome.Unreachable);
        }
    }

    private static T Of<T>(IAlbaHost host) where T : notnull => host.Services.GetRequiredService<T>();

    public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
