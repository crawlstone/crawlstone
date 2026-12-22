using Flint.Features.Compat.Requests;

namespace Flint.Features.Compat;

public static class CompatRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCompat()
        {
            services.AddSingleton<CompatProxies>();
            services.AddSingleton<CompatOptionsMapper>();
            services.AddSingleton<ICompatScraper, CompatScraper>();
            services.AddSingleton<CompatSearchMapper>();
            services.AddSingleton<ICompatSearcher, CompatSearcher>();
            services.AddSingleton<ICompatSiteMapper, CompatSiteMapper>();

            return services;
        }
    }

    extension(WebApplication app)
    {
        // The facade's minimal API routes, which Wolverine does not discover
        public WebApplication MapCompat()
        {
            app.MapUnsupportedRoutes();
            return app;
        }
    }
}
