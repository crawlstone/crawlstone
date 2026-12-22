using Flint.Features.Mapping.Discovery;
using Marten;

namespace Flint.Features.Mapping;

public static class MappingRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddMapping()
        {
            services.AddSingleton<AddressRoom>();
            services.AddSingleton<SiteExplorer>();
            services.AddSingleton<SiteSitemaps>();
            services.AddSingleton<StartPageReader>();
            services.AddSingleton<CachedAddresses>();
            services.AddSingleton<ISiteMapper, SiteMapper>();
            services.ConfigureMarten(options => options.IndexCachedHosts());

            return services;
        }
    }
}
