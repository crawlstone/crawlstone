using Bunit.TestDoubles;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Proxies.Health;
using Crawlstone.Engine.Proxies.Options;
using Crawlstone.Engine.Proxies.ValueObjects;
using Crawlstone.Tests.Security.Secrets.Support;
using Crawlstone.Tests.Testing.Options;
using Crawlstone.Ui.Overlays.Toasts;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Proxies.Support;

// The page and its sheets over a stubbed administration, a live feed of their own and a held clock
public abstract class ProxyPageTestBase : ComponentTestBase
{
    protected const string Member = "Anna Gruber";

    protected const string Ciphertext = "CfDJ8-ciphertext";

    protected StubProxies Proxies { get; } = new();

    protected ProxiesOptions Settings { get; } = new();

    protected LiveFeed Feed { get; } = new(NullLogger<LiveFeed>.Instance);

    protected FullLog Logs { get; } = new();

    protected FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero));

    // In the constructor, so a test may use the navigation manager before it renders
    protected ProxyPageTestBase()
    {
        Services.AddSingleton<IProxyAdministration>(Proxies);
        Services.AddSingleton<ILiveFeed>(Feed);
        Services.AddSingleton<TimeProvider>(Clock);
        Services.AddSingleton<IOptionsMonitor<ProxiesOptions>>(new FixedOptions<ProxiesOptions>(Settings));
        Services.AddSingleton<ToastService>();
        Services.AddValidatorsFromAssemblyContaining<Program>(ServiceLifetime.Singleton, includeInternalTypes: true);
        Logs.Register(Services);
        AddAuthorization().SetAuthorized(Member);
    }

    protected ToastService Toasts => Services.GetRequiredService<ToastService>();

    protected static ProxyState Proxy(int number, ProxyHealth? health = null, bool isEnabled = true)
    {
        var id = new Guid(number, 0, 0, new byte[8]);

        return new ProxyState(
            new ProxyEndpoint(
                id, $"Proxy {number}", ProxyScheme.Http, $"proxy{number}.example", 8080, "anna", Ciphertext, "AT",
                null, isEnabled, DateTimeOffset.UnixEpoch),
            health);
    }
}
