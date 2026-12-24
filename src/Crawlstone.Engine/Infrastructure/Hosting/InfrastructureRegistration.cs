using Crawlstone.Engine.Infrastructure.Authorization;
using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Infrastructure.DataProtection;
using Crawlstone.Engine.Infrastructure.Health;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Engine.Infrastructure.Messaging;
using Crawlstone.Engine.Infrastructure.Persistence;
using Crawlstone.Engine.Infrastructure.Retention;
using Crawlstone.Engine.Infrastructure.Telemetry;

namespace Crawlstone.Engine.Infrastructure.Hosting;

public static class InfrastructureRegistration
{
    extension(WebApplicationBuilder builder)
    {
        // Everything but the features
        public WebApplicationBuilder AddCrawlstoneInfrastructure()
        {
            var shutdown = ShutdownOptions.Read(builder.Configuration);
            builder.Services.AddCrawlstoneShutdown(shutdown);
            builder.Services.AddHostedService<OperatorHints>();

            builder.Services.AddCrawlstonePersistence(builder.Configuration);
            builder.AddCrawlstoneMessaging(shutdown.GracePeriod + ShutdownOptions.Unwinding);
            builder.AddCrawlstoneTelemetry();
            builder.Services.AddCrawlstoneHealth();
            builder.Services.AddCrawlstoneHttp(builder.Configuration);
            builder.Services.AddCrawlstoneDataProtection(builder.Configuration);
            builder.Services.AddCrawlstoneAuthorization();
            builder.Services.AddCrawlstoneBlobs();
            builder.Services.AddCrawlstoneRetention();
            builder.Services.AddCrawlstoneLiveFeed();

            return builder;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication MapCrawlstoneInfrastructure()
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
}
