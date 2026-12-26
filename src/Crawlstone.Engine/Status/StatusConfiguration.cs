namespace Crawlstone.Engine.Status;

public static class StatusConfiguration
{
    public static IServiceCollection AddStatus(this IServiceCollection services) => services.AddSingleton<AppVersion>();
}
