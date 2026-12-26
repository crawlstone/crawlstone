using Crawlstone.Engine.Common.Http;
using Crawlstone.Engine.Common.Options;
using Crawlstone.Engine.Critterstack.Retention;
using Crawlstone.Engine.Features.Scraping.Caching;
using Marten;
using Microsoft.AspNetCore.OpenApi;

namespace Crawlstone.Engine.Features.Scraping;

public static class ScrapingRegistration
{
    public static IServiceCollection AddScraping(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<PageCacheOptions>(PageCacheOptions.Section);

        services.AddSingleton<PageCache>();
        services.AddSingleton<ModelFormats>();
        services.AddSingleton<ResultFiles>();
        services.AddSingleton<PageSource>();
        services.AddSingleton<PageFlights>();
        services.AddSingleton<IScraper, Scraper>();
        services.AddSingleton<ScrapesInProgress>();

        services.Configure<OpenApiOptions>(OpenApiConfiguration.Document, options =>
            options.AddSchemaTransformer(FormatRequestSchema.DescribeAsync));

        services.ConfigureMarten(options =>
            options.Schema.For<CachedPage>().Index(page => page.ExpiresAt));
        services.AddRetention<CachedPage>(page => page.ExpiresAt);

        return services;
    }
}
