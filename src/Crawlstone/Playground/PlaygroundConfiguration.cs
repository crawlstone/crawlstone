using Crawlstone.Engine.Features;
using Crawlstone.Playground.Runs;

namespace Crawlstone.Playground;

public static class PlaygroundConfiguration
{
    public static IServiceCollection AddPlayground(this IServiceCollection services)
    {
        services.AddSingleton<FetchWatch>();
        services.AddSingleton<PlaygroundRunner>();

        return services;
    }
}
