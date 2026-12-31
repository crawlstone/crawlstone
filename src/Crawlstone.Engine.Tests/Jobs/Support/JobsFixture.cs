using Crawlstone.Engine.Fetch.Addresses;
using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Runs;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Settings.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Marten;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Trace;
using Wolverine;

namespace Crawlstone.Engine.Tests.Jobs.Support;

public sealed class JobsFixture(PostgresServer server) : FixtureBase(server)
{
    // Another instance on the same database, for the same sites
    public IAlbaHost Other { get; private set; } = null!;

    public ScriptedSites Sites { get; } = new();

    // Of the first instance alone; the other one has no gate
    public ScriptedGate Gate { get; } = new();

    public ScriptedSharing Sharing { get; } = new();

    public FailingSettles Settles { get; } = new();

    public BrokenSaves Saves { get; } = new();

    // What both instances log, of Crawlstone's own code at any level
    public LogRecorder Logs { get; } = new();

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Other = await TestHost.StartAsync(ConfigureOther);
    }

    // What an exporter would get of the first instance
    public FullTrace Spans { get; } = new();

    protected override void Configure(IWebHostBuilder builder) =>
        builder.ConfigureServices(services =>
        {
            Script(services);
            services.AddSingleton<IJobGate>(Gate);
            services.AddSingleton<IJobSharing>(Sharing);
            services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(Spans));
        });

    private void ConfigureOther(IWebHostBuilder builder)
    {
        var connectionString = Host.Services
            .GetRequiredService<IConfiguration>()
            .GetValue<string>(PersistenceConfiguration.ConnectionStringKey);

        builder.UseSetting(PersistenceConfiguration.ConnectionStringKey, connectionString);
        builder.UseSetting(ShutdownOptions.GracePeriodKey, "00:00:02");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting(TelemetryConfiguration.OtlpEndpointVariable, "");

        // Or it would ask the developer's proxy for the test site, which answers a 502
        builder.UseSetting(EgressOptions.EnvironmentVariable, "");
        builder.UseSetting(ChromeOptions.EnvironmentVariable, "");
        builder.ConfigureServices(services =>
        {
            services.RunWolverineInSoloMode();
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IHostResolver>(Site.Resolver);
            services.Configure<FetchingOptions>(OpenTestSite);
        });

        builder.ConfigureServices(Script);
    }

    private static void OpenTestSite(FetchingOptions options)
    {
        options.HostDelayMs = 0;
        options.AllowedPrivateHosts = [.. SiteHosts.All];
    }

    private void Script(IServiceCollection services)
    {
        services.AddLogging(logging => logging
            .AddProvider(Logs)
            .AddFilter<LogRecorder>("Crawlstone", LogLevel.Trace));
        services.ConfigureMarten(options => options.Listeners.Add(Settles));
        services.ConfigureMarten(options => options.Listeners.Add(Saves));
        services.AddSingleton<IScraper>(provider =>
            new ScriptedScraper(ActivatorUtilities.CreateInstance<Scraper>(provider), Sites));
    }

    public override async ValueTask DisposeAsync()
    {
        await Other.DisposeAsync();
        await base.DisposeAsync();
    }
}
