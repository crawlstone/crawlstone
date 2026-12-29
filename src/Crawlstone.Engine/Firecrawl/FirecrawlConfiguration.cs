using Crawlstone.Engine.Firecrawl.Account;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Firecrawl.Jobs;
using Crawlstone.Engine.Firecrawl.Map;
using Crawlstone.Engine.Firecrawl.Options;
using Crawlstone.Engine.Firecrawl.Parse;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Firecrawl.Search;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Jobs;

namespace Crawlstone.Engine.Firecrawl;

public static class FirecrawlConfiguration
{
    // A watcher whose machine is gone answers no ping
    private static readonly TimeSpan DeadAfter = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddFirecrawl(this IServiceCollection services)
    {
        services.AddSingleton<CompatProxies>();
        services.AddSingleton<CompatOptionsMapper>();
        services.AddSingleton<ICompatScraper, CompatScraper>();
        services.AddSingleton<CompatUploadReader>();
        services.AddSingleton<ICompatParser, CompatParser>();
        services.AddSingleton<UploadRoom>();
        services.AddSingleton<CompatSearchMapper>();
        services.AddSingleton<ICompatSearcher, CompatSearcher>();
        services.AddSingleton<ICompatSiteMapper, CompatSiteMapper>();
        services.AddSingleton<ICompatActivityReader, CompatActivityReader>();
        services.AddSingleton<PublicAddress>();
        services.AddSingleton<CrawlPlanner>();
        services.AddSingleton<CompatJobMapper>();
        services.AddSingleton<ICompatJobs, CompatJobs>();
        services.AddSingleton<ICompatJobStarter, CompatJobStarter>();
        services.AddSingleton<IWebhookDocuments, CompatWebhookDocuments>();
        services.AddOptionsWithFluentValidation<PublicAddressOptions>(PublicAddressOptions.Section);

        return services;
    }

    // The facade's sockets, and its minimal API routes, which Wolverine does not discover
    public static WebApplication MapFirecrawl(this WebApplication app)
    {
        // Not for the dashboard's own socket
        app.UseWhen(
            context => SocketKeyAttribute.IsAskedBy(context.Request),
            watched => watched
                .UseWebSockets(new WebSocketOptions { KeepAliveTimeout = DeadAfter })
                .UseMiddleware<CompatJobSockets>());
        app.MapUnsupportedRoutes();
        return app;
    }
}
