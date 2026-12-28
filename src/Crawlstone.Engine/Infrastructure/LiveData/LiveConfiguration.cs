namespace Crawlstone.Engine.Infrastructure.LiveData;

public static class LiveConfiguration
{
    public static IServiceCollection AddCrawlstoneLiveFeed(this IServiceCollection services) =>
        services.AddSingleton<ILiveFeed, LiveFeed>();
}
