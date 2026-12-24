using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Addresses;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Infrastructure.Hosting;
using Crawlstone.Engine.Infrastructure.Persistence;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Wolverine;

namespace Crawlstone.Tests.Testing.Fixtures;

// The real Program on a database of its own, with the test messages' handlers and a clock the tests hold
public abstract class FixtureBase(PostgresServer server) : IAsyncLifetime
{
    // A fixed start, so what a test reads from the clock repeats on every run
    private static readonly DateTimeOffset Start = new(2026, 11, 2, 8, 0, 0, TimeSpan.Zero);

    public IAlbaHost Host { get; private set; } = null!;

    // The only site the host can reach
    public TestSite Site { get; } = new();

    public FakeTimeProvider Clock { get; } = new(Start);

    public virtual async ValueTask InitializeAsync()
    {
        await Site.StartAsync();
        var connectionString = await server.CreateDatabaseAsync(GetType().Name);

        Host = await StartHostAsync(builder => ConfigureSettings(builder, connectionString));
    }

    protected virtual Task<IAlbaHost> StartHostAsync(Action<IWebHostBuilder> configureSettings) =>
        TestHost.StartAsync(builder =>
        {
            configureSettings(builder);
            builder.ConfigureServices(ConfigureServices);
            Configure(builder);
        });

    // Runs last, so a derived fixture's settings win over the defaults; without one the fake admin is signed in
    protected virtual void Configure(IWebHostBuilder builder)
    {
    }

    private static void ConfigureSettings(IWebHostBuilder builder, string connectionString)
    {
        builder.UseSetting($"ConnectionStrings:{PersistenceRegistration.ConnectionStringName}", connectionString);

        // A paused queue would hold every shutdown for the default 30 seconds
        builder.UseSetting($"{ShutdownOptions.Section}:{nameof(ShutdownOptions.GracePeriod)}", "00:00:02");

        // Warnings and errors only, so a failing test's output shows what went wrong
        builder.UseSetting("Logging:LogLevel:Default", "Warning");

        // An endpoint in the developer's environment never receives a test's telemetry
        builder.UseSetting(TelemetryRegistration.OtlpEndpointVariable, "");

        // Nor does its proxy carry a test's requests to the internet
        builder.UseSetting(EgressOptions.EnvironmentVariable, "");

        // Nor does a proxy of a test ask a real page whether it works
        builder.UseSetting(RuntimeSettingsRegistration.KeyOf($"Proxies:{nameof(ProxiesOptions.TestUrl)}"), "");

        // Only the browser's own tests pay for a Chrome
        builder.UseSetting(ChromeOptions.EnvironmentVariable, "");
    }

    protected void ConfigureServices(IServiceCollection services)
    {
        services.RunWolverineInSoloMode();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IHostResolver>(Site.Resolver);
        services.Configure<FetchingOptions>(OpenTestSite);
        services.ConfigureWolverine(options => options.Discovery.IncludeAssembly(typeof(FixtureBase).Assembly));
    }

    // The guard stays on for every other name, and no test waits for the gap between two requests
    private static void OpenTestSite(FetchingOptions options)
    {
        options.HostDelayMs = 0;
        options.AllowedPrivateHosts = [.. SiteHosts.All];
    }

    // The database goes with the shared server at the end of the run
    public virtual async ValueTask DisposeAsync()
    {
        await Host.DisposeAsync();
        await Site.DisposeAsync();
    }
}
