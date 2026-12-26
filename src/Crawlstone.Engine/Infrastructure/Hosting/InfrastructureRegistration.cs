using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Infrastructure.Health;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Engine.Infrastructure.Messaging;
using Crawlstone.Engine.Infrastructure.Persistence;
using Crawlstone.Engine.Infrastructure.Retention;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Engine.Security;

namespace Crawlstone.Engine.Infrastructure.Hosting;

public static class InfrastructureRegistration
{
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
}
