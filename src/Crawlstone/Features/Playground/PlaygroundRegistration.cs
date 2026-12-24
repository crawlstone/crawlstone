using Crawlstone.Engine.Features;

namespace Crawlstone.Features.Playground;

public static class PlaygroundRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddPlayground()
        {
            services.AddSingleton<FetchWatch>();
            services.AddSingleton<PlaygroundRunner>();

            return services;
        }
    }
}
