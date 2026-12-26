using Crawlstone.Engine.Common.Settings;
using Crawlstone.Engine.Common.Shutdown;
using Crawlstone.Engine.Features;
using FluentValidation;

namespace Crawlstone.Engine;

/// <summary>
/// The whole backend, for any ASP.NET Core host: the features, their API and what works behind it.
/// </summary>
public static class EngineRegistration
{
    public static WebApplicationBuilder AddCrawlstoneEngine(this WebApplicationBuilder builder)
    {
        builder.AddEnvironmentNames();

        // Before the rest, since its lifecycle services prepare what those of the features read
        builder.AddStoredConfiguration();
        builder.Services.AddValidatorsFromAssembly(
            typeof(EngineRegistration).Assembly, ServiceLifetime.Singleton, includeInternalTypes: true);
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
