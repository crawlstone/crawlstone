using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Engine.Proxies.Options;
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

    // The pages the tests' visits go to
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
        builder.UseSetting(PersistenceConfiguration.ConnectionStringKey, connectionString);

        // A paused queue would hold every shutdown for the default 30 seconds
        builder.UseSetting(ShutdownOptions.GracePeriodKey, "00:00:02");

        // Warnings and errors only, so a failing test's output shows what went wrong
        builder.UseSetting("Logging:LogLevel:Default", "Warning");

        // An endpoint in the developer's environment never receives a test's telemetry
        builder.UseSetting(TelemetryConfiguration.OtlpEndpointVariable, "");

        // Nor does its proxy carry a test's requests to the internet
        builder.UseSetting(EgressOptions.EnvironmentVariable, "");

        // Nor does a proxy of a test ask a real page whether it works
        builder.UseSetting($"Proxies:{nameof(ProxiesOptions.TestUrl)}", "");

        // Nor does a test search through the developer's SearXNG
        builder.UseSetting("SearXng:BaseUrl", "");

        // Only the browser's own tests pay for a Chrome
        builder.UseSetting("CHROME_PATH", "");
    }

    protected void ConfigureServices(IServiceCollection services)
    {
        services.RunWolverineInSoloMode();
        services.AddSingleton<TimeProvider>(Clock);
        services.Configure<FetchingOptions>(OpenTestSite);
        services.ConfigureWolverine(options => options.Discovery.IncludeAssembly(typeof(FixtureBase).Assembly));
    }

    // The guard stays on for every other address, and no test waits for the gap between two requests
    private static void OpenTestSite(FetchingOptions options)
    {
        options.HostDelayMs = 0;
        options.AllowedPrivateHosts = [TestSite.Loopback, "localhost"];
    }

    // The database goes with the shared server at the end of the run
    public virtual async ValueTask DisposeAsync()
    {
        await Host.DisposeAsync();
        await Site.DisposeAsync();
    }
}
