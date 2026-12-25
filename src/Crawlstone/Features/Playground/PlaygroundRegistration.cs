using Crawlstone.Engine.Features;

namespace Crawlstone.Features.Playground;

public static class PlaygroundRegistration
{
    public static IServiceCollection AddPlayground(this IServiceCollection services)
    {
        services.AddSingleton<FetchWatch>();
        services.AddSingleton<PlaygroundRunner>();

        return services;
    }
}
