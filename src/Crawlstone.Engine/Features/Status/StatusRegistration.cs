namespace Crawlstone.Engine.Features.Status;

public static class StatusRegistration
{
    public static IServiceCollection AddStatus(this IServiceCollection services) => services.AddSingleton<AppVersion>();
}
