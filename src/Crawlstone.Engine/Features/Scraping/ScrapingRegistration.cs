using Crawlstone.Engine.Features.Scraping.Caching;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Retention;
using Marten;
using Microsoft.AspNetCore.OpenApi;

namespace Crawlstone.Engine.Features.Scraping;

public static class ScrapingRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddScraping()
        {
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
}
