namespace Crawlstone.Engine.Infrastructure.Shutdown;

public static class ShutdownConfiguration
{
    public static IServiceCollection AddCrawlstoneShutdown(this IServiceCollection services, ShutdownOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton<ShutdownSignal>();
        services.AddSingleton<RunningRequests>();
        services.AddHostedService<GracefulShutdown>();
        services.Configure<HostOptions>(host => host.ShutdownTimeout = options.Limit);

        return services;
    }
}
