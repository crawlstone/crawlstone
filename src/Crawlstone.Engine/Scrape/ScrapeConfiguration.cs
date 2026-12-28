using Crawlstone.Engine.Infrastructure.Critterstack.Retention;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Runs;
using Marten;
using Microsoft.AspNetCore.OpenApi;

namespace Crawlstone.Engine.Scrape;

public static class ScrapeConfiguration
{
    public static IServiceCollection AddScrape(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<PageCacheOptions>(PageCacheOptions.Section);
        services.AddEditableSection<PageCacheOptions>(PageCacheSection.Editable);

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
