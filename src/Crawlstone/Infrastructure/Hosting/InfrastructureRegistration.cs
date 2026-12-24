using Crawlstone.Infrastructure.Authentication;
using Crawlstone.Infrastructure.Authorization;
using Crawlstone.Infrastructure.Blobs;
using Crawlstone.Infrastructure.DataProtection;
using Crawlstone.Infrastructure.Health;
using Crawlstone.Infrastructure.Http;
using Crawlstone.Infrastructure.Live;
using Crawlstone.Infrastructure.Messaging;
using Crawlstone.Infrastructure.Persistence;
using Crawlstone.Infrastructure.Rendering;
using Crawlstone.Infrastructure.Retention;
using Crawlstone.Infrastructure.Telemetry;

namespace Crawlstone.Infrastructure.Hosting;

public static class InfrastructureRegistration
{
    extension(WebApplicationBuilder builder)
    {
        // Everything but the features, which Program.cs adds one line each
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
            builder.AddCrawlstoneAuthentication();
            builder.Services.AddCrawlstoneAuthorization();
            builder.Services.AddSignInPolicies();
            builder.Services.AddCrawlstoneRendering();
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
            app.MapCrawlstoneAuthentication();
            app.MapCrawlstoneRendering();

            return app;
        }
    }
}
