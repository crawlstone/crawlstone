using Crawlstone.Dashboard.Playground.Runs;
using FluentValidation;

namespace Crawlstone.Dashboard.Playground;

public static class PlaygroundConfiguration
{
    /// <summary>
    /// Adds what <c>PlaygroundBoard</c> needs beside the Engine.
    /// </summary>
    public static IServiceCollection AddPlayground(this IServiceCollection services)
    {
        services.AddSingleton<FetchWatch>();
        services.AddSingleton<PlaygroundRunner>();
        services.AddValidatorsFromAssemblyContaining<PlaygroundRunner>(
            ServiceLifetime.Singleton, includeInternalTypes: true);

        return services;
    }
}
