using Crawlstone.Engine.Common.Options;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Jobs.Webhooks;

namespace Crawlstone.Engine.Firecrawl;

public static class FirecrawlConfiguration
{
    public static IServiceCollection AddFirecrawl(this IServiceCollection services)
    {
        services.AddSingleton<CompatProxies>();
        services.AddSingleton<CompatOptionsMapper>();
        services.AddSingleton<ICompatScraper, CompatScraper>();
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
