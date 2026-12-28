using Crawlstone.Engine.Infrastructure.Critterstack.Retention;
using Crawlstone.Engine.Map.Discovery;
using Crawlstone.Engine.Map.Sitemaps;
using Marten;

namespace Crawlstone.Engine.Map;

public static class MapConfiguration
{
    public static IServiceCollection AddMap(this IServiceCollection services)
    {
        services.AddSingleton<AddressRoom>();
        services.AddSingleton<SiteExplorer>();
        services.AddSingleton<SitemapCache>();
        services.AddSingleton<SitemapReader>();
        services.AddSingleton<SiteSitemaps>();
        services.AddSingleton<StartPageReader>();
        services.AddSingleton<CachedAddresses>();
        services.AddSingleton<ISiteMapper, SiteMapper>();
        services.ConfigureMarten(options => options.IndexCachedHosts());
        services.ConfigureMarten(options => options.Schema.For<SitemapEntry>().Index(entry => entry.ExpiresAt));
        services.AddRetention<SitemapEntry>(entry => entry.ExpiresAt);

        return services;
    }
}
