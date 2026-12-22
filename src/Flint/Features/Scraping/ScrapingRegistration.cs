using Flint.Features.Scraping.Caching;
using Flint.Infrastructure.Http;
using Marten;
using Microsoft.AspNetCore.OpenApi;

namespace Flint.Features.Scraping;

public static class ScrapingRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddScraping()
        {
            services.AddSingleton<PageCache>();
            services.AddSingleton<ResultFiles>();
            services.AddSingleton<PageSource>();
            services.AddSingleton<PageFlights>();
            services.AddSingleton<IScraper, Scraper>();
            services.AddSingleton<ScrapesInProgress>();

            services.Configure<OpenApiOptions>(OpenApiRegistration.Document, options =>
                options.AddSchemaTransformer(FormatRequestSchema.DescribeAsync));

            // The sweep finds what has expired by it
            services.ConfigureMarten(options =>
                options.Schema.For<CachedPage>().Index(page => page.ExpiresAt));

            return services;
        }
    }
}
