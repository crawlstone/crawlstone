using Crawlstone.Engine.Features.Compat.Requests;
using Crawlstone.Engine.Features.Jobs.Webhooks;
using Crawlstone.Engine.Infrastructure.Validation;
using FluentValidation;

namespace Crawlstone.Engine.Features.Compat;

public static class CompatRegistration
{
    public static IServiceCollection AddCompat(this IServiceCollection services)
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
        services.AddSingleton<IValidator<PublicAddressOptions>, PublicAddressOptionsValidator>();
        services.AddOptionsWithFluentValidation<PublicAddressOptions>(PublicAddressOptions.Section);

        return services;
    }

    // The facade's minimal API routes, which Wolverine does not discover
    public static WebApplication MapCompat(this WebApplication app)
    {
        app.MapUnsupportedRoutes();
        return app;
    }
}
