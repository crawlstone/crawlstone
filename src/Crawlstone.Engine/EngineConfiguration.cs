using Crawlstone.Engine.Activity;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.Audit;
using Crawlstone.Engine.Content;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Firecrawl;
using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Infrastructure.Critterstack.Nodes;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Critterstack.Retention;
using Crawlstone.Engine.Infrastructure.Health;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Infrastructure.Security;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Map;
using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Search;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Status;
using FluentValidation;

namespace Crawlstone.Engine;

/// <summary>
/// The whole backend, for any ASP.NET Core host: the features, their API and what works behind it.
/// </summary>
public static class EngineConfiguration
{
    public static WebApplicationBuilder AddCrawlstoneEngine(this WebApplicationBuilder builder)
    {
        builder.AddEnvironmentNames();

        // Before the rest, since its lifecycle services prepare what those of the features read
        builder.AddStoredConfiguration();
        builder.Services.AddValidatorsFromAssembly(
            typeof(EngineConfiguration).Assembly, ServiceLifetime.Singleton, includeInternalTypes: true);
        builder.AddCrawlstoneInfrastructure();
        builder.Services.AddFeatures();

        return builder;
    }

    /// <summary>
    /// Maps the Engine's pipeline and API onto the app.
    /// Every path without an endpoint of the host is closed.
    /// </summary>
    public static WebApplication MapCrawlstoneEngine(this WebApplication app)
    {
        app.MapCrawlstoneInfrastructure();
        app.MapFeatures();

        return app;
    }

    /// <summary>
    /// Adds everything but the features.
    /// </summary>
    public static WebApplicationBuilder AddCrawlstoneInfrastructure(this WebApplicationBuilder builder)
    {
        var shutdown = ShutdownOptions.Read(builder.Configuration);
        builder.Services.AddCrawlstoneShutdown(shutdown);
        builder.Services.AddHostedService<OperatorHints>();

        builder.Services.AddCrawlstonePersistence(builder.Configuration);
        builder.AddCrawlstoneMessaging(shutdown.GracePeriod + ShutdownOptions.Unwinding);
        builder.AddCrawlstoneTelemetry();
        builder.Services.AddCrawlstoneHealth();
        builder.Services.AddCrawlstoneHttp();
        builder.Services.AddCrawlstoneSecurity(builder.Configuration);
        builder.Services.AddCrawlstoneBlobs();
        builder.Services.AddCrawlstoneRetention();
        builder.Services.AddCrawlstoneLiveFeed();

        return builder;
    }

    public static WebApplication MapCrawlstoneInfrastructure(this WebApplication app)
    {
        var pages = app.Services.GetService<IHostPages>();
        app.UseCrawlstoneHttp(pages);

        // Behind the error handling and the authorization, ahead of every endpoint
        app.UseMiddleware<RequestDrain>();
        pages?.UseDrain(app);

        app.MapCrawlstoneHealth();

        return app;
    }

    // Every feature of the Engine, in the order of their dependencies: a lower one never names a higher one
    public static IServiceCollection AddFeatures(this IServiceCollection services) =>
        services
            .AddStatus()
            .AddSettings()
            .AddAudit()
            .AddApiKeys()
            .AddProxies()
            .AddFetch()
            .AddActivity()
            .AddContent()
            .AddExtraction()
            .AddScrape()
            .AddSearch()
            .AddMap()
            .AddJobs()
            .AddFirecrawl();

    // What a feature maps itself; Wolverine finds the other endpoints
    public static WebApplication MapFeatures(this WebApplication app) => app.MapFirecrawl();
}
