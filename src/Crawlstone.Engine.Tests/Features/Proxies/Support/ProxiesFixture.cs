using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Addresses;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Infrastructure.Hosting;
using Crawlstone.Engine.Infrastructure.Persistence;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Crawlstone.Engine.Tests.Features.Proxies.Support;

// Two instances on one database that may use the proxies of the tests; the first one records everything it logs
public sealed class ProxiesFixture(PostgresServer server) : FixtureBase(server)
{
    public FullLog Logs { get; } = new();

    // Answers the tests of proxies
    public SiteHost TestPage { get; private set; } = null!;

    public IAlbaHost Other { get; private set; } = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Other = await StartOtherAsync();
    }

    protected override void Configure(IWebHostBuilder builder)
    {
        TestPage = Site.NewHost().Answer("/ip", SiteAnswers.Text("203.0.113.7"));
        Allow(builder);
        builder.ConfigureServices(Logs.Register);
        builder.UseSetting(ChromeOptions.EnvironmentVariable, TestChrome.Path);
    }

    private void Allow(IWebHostBuilder builder)
    {
        builder.UseSetting(KeyOf(nameof(ProxiesOptions.TestUrl)), "");
        builder.UseSetting(KeyOf($"{nameof(ProxiesOptions.AllowedPrivateHosts)}:0"), "127.0.0.1");
    }

    private async Task<IAlbaHost> StartOtherAsync()
    {
        var connectionString = Host.Services
            .GetRequiredService<IConfiguration>()
            .GetConnectionString(PersistenceRegistration.ConnectionStringName);

        return await TestHost.StartAsync(builder =>
        {
            builder.UseSetting($"ConnectionStrings:{PersistenceRegistration.ConnectionStringName}", connectionString);
            builder.UseSetting($"{ShutdownOptions.Section}:{nameof(ShutdownOptions.GracePeriod)}", "00:00:02");
            builder.UseSetting("Logging:LogLevel:Default", "Warning");
            builder.UseSetting(TelemetryRegistration.OtlpEndpointVariable, "");
            builder.UseSetting(EgressOptions.EnvironmentVariable, "");
            builder.UseSetting(ChromeOptions.EnvironmentVariable, "");
            Allow(builder);

            builder.ConfigureServices(services =>
            {
                services.RunWolverineInSoloMode();
                services.AddSingleton<TimeProvider>(Clock);
                services.AddSingleton<IHostResolver>(Site.Resolver);
                services.Configure<FetchingOptions>(options => options.AllowedPrivateHosts = [.. SiteHosts.All]);
            });
        });
    }

    private static string KeyOf(string setting) => RuntimeSettingsRegistration.KeyOf($"Proxies:{setting}");

    public override async ValueTask DisposeAsync()
    {
        await Other.DisposeAsync();
        await base.DisposeAsync();
    }
}
