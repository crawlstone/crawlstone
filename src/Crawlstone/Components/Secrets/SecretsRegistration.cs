using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Crawlstone.Components.Secrets;

public static class SecretsRegistration
{
    extension(IServiceCollection services)
    {
        /// <summary>Registers what tells <see cref="RenderWatch{T}"/> that a browser is there.</summary>
        public IServiceCollection AddSecrets()
        {
            services.AddScoped<BrowserLine>();
            services.AddScoped<CircuitHandler>(provider => provider.GetRequiredService<BrowserLine>());

            return services;
        }
    }
}
