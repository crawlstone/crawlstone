namespace Crawlstone.Engine.Infrastructure.Hosting;

public static class ShutdownRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCrawlstoneShutdown(ShutdownOptions options)
        {
            services.AddSingleton(options);
            services.AddSingleton<ShutdownSignal>();
            services.AddSingleton<RunningRequests>();
            services.AddHostedService<GracefulShutdown>();
            services.Configure<HostOptions>(host => host.ShutdownTimeout = options.Limit);

            return services;
        }
    }
}
