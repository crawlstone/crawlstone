namespace Flint.Infrastructure.Hosting;

public static class ShutdownRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddFlintShutdown(ShutdownOptions options)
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
