namespace Crawlstone.Engine.Infrastructure.Live;

public static class LiveRegistration
{
    public static IServiceCollection AddCrawlstoneLiveFeed(this IServiceCollection services) =>
        services.AddSingleton<ILiveFeed, LiveFeed>();
}
