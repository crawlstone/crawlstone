namespace Flint.Features.Scraping;

public static class ScrapingRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddScraping() => services;
    }
}
