using Crawlstone.Engine.Features.Mapping.Discovery;
using Crawlstone.Engine.Features.Mapping.Sitemaps;
using Crawlstone.Engine.Infrastructure.Retention;
using Marten;

namespace Crawlstone.Engine.Features.Mapping;

public static class MappingRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddMapping()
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
}
