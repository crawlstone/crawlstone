using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Firecrawl.Jobs;
using Crawlstone.Engine.Firecrawl.Map;
using Crawlstone.Engine.Firecrawl.Options;
using Crawlstone.Engine.Firecrawl.Parse;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Firecrawl.Search;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Jobs;

namespace Crawlstone.Engine.Firecrawl;

public static class FirecrawlConfiguration
{
    public static IServiceCollection AddFirecrawl(this IServiceCollection services)
    {
        services.AddSingleton<CompatProxies>();
        services.AddSingleton<CompatOptionsMapper>();
        services.AddSingleton<ICompatScraper, CompatScraper>();
        services.AddSingleton<CompatUploadReader>();
        services.AddSingleton<ICompatParser, CompatParser>();
        services.AddSingleton<CompatSearchMapper>();
        services.AddSingleton<ICompatSearcher, CompatSearcher>();
        services.AddSingleton<ICompatSiteMapper, CompatSiteMapper>();
        services.AddSingleton<PublicAddress>();
        services.AddSingleton<CompatJobMapper>();
        services.AddSingleton<ICompatJobs, CompatJobs>();
        services.AddSingleton<ICompatJobStarter, CompatJobStarter>();
        services.AddSingleton<IWebhookDocuments, CompatWebhookDocuments>();
        services.AddOptionsWithFluentValidation<PublicAddressOptions>(PublicAddressOptions.Section);

        return services;
    }

    // The facade's minimal API routes, which Wolverine does not discover
    public static WebApplication MapFirecrawl(this WebApplication app)
    {
        app.MapUnsupportedRoutes();
        return app;
    }
}
