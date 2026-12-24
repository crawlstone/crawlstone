namespace Crawlstone.Engine.Infrastructure.Live;

public static class LiveRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCrawlstoneLiveFeed() => services.AddSingleton<ILiveFeed, LiveFeed>();
    }
}
