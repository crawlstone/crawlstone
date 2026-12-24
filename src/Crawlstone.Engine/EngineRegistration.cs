using Crawlstone.Engine.Features;
using Crawlstone.Engine.Infrastructure.Hosting;

namespace Crawlstone.Engine;

/// <summary>The whole backend, for any ASP.NET Core host: the features, their API and what works behind it.</summary>
public static class EngineRegistration
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddCrawlstoneEngine()
        {
            // First, since its lifecycle services prepare what those of the features read
            builder.AddCrawlstoneInfrastructure();
            builder.Services.AddFeatures();

            return builder;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>The pipeline and the API. Every path without an endpoint of the host is closed.</summary>
        public WebApplication MapCrawlstoneEngine()
        {
            app.MapCrawlstoneInfrastructure();
            app.MapFeatures();

            return app;
        }
    }
}
