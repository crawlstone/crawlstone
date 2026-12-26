using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Crawlstone.Common.Secrets;

public static class SecretsConfiguration
{
    /// <summary>
    /// Registers what tells <see cref="RenderWatch{T}"/> that a browser is there.
    /// </summary>
    public static IServiceCollection AddSecrets(this IServiceCollection services)
    {
        services.AddScoped<BrowserLine>();
        services.AddScoped<CircuitHandler>(provider => provider.GetRequiredService<BrowserLine>());

        return services;
    }
}
