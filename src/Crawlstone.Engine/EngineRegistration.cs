using Crawlstone.Engine.Features;
using Crawlstone.Engine.Infrastructure.Hosting;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine;

/// <summary>
/// The whole backend, for any ASP.NET Core host: the features, their API and what works behind it.
/// </summary>
public static class EngineRegistration
{
    public static WebApplicationBuilder AddCrawlstoneEngine(this WebApplicationBuilder builder)
    {
        // First, since its lifecycle services prepare what those of the features read
        builder.AddStoredConfiguration();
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
}
