using Crawlstone.Engine.Features.Compat.Requests;
using Crawlstone.Engine.Features.Jobs.Webhooks;

namespace Crawlstone.Engine.Features.Compat;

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
            services.AddSingleton<PublicAddress>();
            services.AddSingleton<CompatJobMapper>();
            services.AddSingleton<ICompatJobs, CompatJobs>();
            services.AddSingleton<ICompatJobStarter, CompatJobStarter>();
            services.AddSingleton<IWebhookDocuments, CompatWebhookDocuments>();
            services
                .AddOptions<PublicAddressOptions>()
                .BindConfiguration(PublicAddressOptions.Section)
                .Validate(options => options.IsValid, "Crawlstone:PublicUrl must be an http or https address.")
                .ValidateOnStart();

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
