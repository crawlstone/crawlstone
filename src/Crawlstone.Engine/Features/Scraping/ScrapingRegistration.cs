using Crawlstone.Engine.Features.Scraping.Caching;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Retention;
using Crawlstone.Engine.Infrastructure.Validation;
using FluentValidation;
using Marten;
using Microsoft.AspNetCore.OpenApi;

namespace Crawlstone.Engine.Features.Scraping;

public static class ScrapingRegistration
{
    public static IServiceCollection AddScraping(this IServiceCollection services)
    {
        services.AddSingleton<IValidator<PageCacheOptions>, PageCacheOptionsValidator>();
        services.AddOptionsWithFluentValidation<PageCacheOptions>(PageCacheOptions.Section);

        services.AddSingleton<PageCache>();
        services.AddSingleton<ModelFormats>();
        services.AddSingleton<ResultFiles>();
        services.AddSingleton<PageSource>();
        services.AddSingleton<PageFlights>();
        services.AddSingleton<IScraper, Scraper>();
        services.AddSingleton<ScrapesInProgress>();

        services.Configure<OpenApiOptions>(OpenApiRegistration.Document, options =>
            options.AddSchemaTransformer(FormatRequestSchema.DescribeAsync));

        services.ConfigureMarten(options =>
            options.Schema.For<CachedPage>().Index(page => page.ExpiresAt));
        services.AddRetention<CachedPage>(page => page.ExpiresAt);

        return services;
    }
}
