using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Addresses;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Hosting;
using Crawlstone.Engine.Infrastructure.Persistence;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Engine.Tests.Features.Settings.Support;
using Crawlstone.Engine.Tests.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Marten;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Trace;
using Wolverine;

namespace Crawlstone.Engine.Tests.Features.Jobs.Support;

public sealed class JobsFixture(PostgresServer server) : FixtureBase(server)
{
    // Another instance on the same database, for the same sites
    public IAlbaHost Other { get; private set; } = null!;

    public ScriptedSites Sites { get; } = new();

    public FailingSettles Settles { get; } = new();

    // The warnings of both instances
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
            services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(Spans));
        });

    private void ConfigureOther(IWebHostBuilder builder)
    {
        var connectionString = Host.Services
            .GetRequiredService<IConfiguration>()
            .GetConnectionString(PersistenceRegistration.ConnectionStringName);

        builder.UseSetting($"ConnectionStrings:{PersistenceRegistration.ConnectionStringName}", connectionString);
        builder.UseSetting($"{ShutdownOptions.Section}:{nameof(ShutdownOptions.GracePeriod)}", "00:00:02");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting(TelemetryRegistration.OtlpEndpointVariable, "");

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
        services.AddLogging(logging => logging.AddProvider(Logs));
        services.ConfigureMarten(options => options.Listeners.Add(Settles));
        services.AddSingleton<IScraper>(provider =>
            new ScriptedScraper(ActivatorUtilities.CreateInstance<Scraper>(provider), Sites));
    }

    public override async ValueTask DisposeAsync()
    {
        await Other.DisposeAsync();
        await base.DisposeAsync();
    }
}
