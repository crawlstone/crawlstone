using Flint.Features.Scraping.Caching;
using Marten;

namespace Flint.Features.Scraping;

public static class ScrapingRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddScraping()
        {
            services.AddSingleton<PageCache>();
            services.AddSingleton<PageSource>();
            services.AddSingleton<PageFlights>();
            services.AddSingleton<IScraper, Scraper>();

            // The sweep finds what has expired by it
            services.ConfigureMarten(options =>
                options.Schema.For<CachedPage>().Index(page => page.ExpiresAt));

            return services;
        }
    }
}
