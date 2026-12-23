using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Crawlstone.Tests.Testing.Fixtures;

/// <summary>Starts a host of the real Program that is gone from memory once it ended, or once its start failed.</summary>
public static class TestHost
{
    public static async Task<IAlbaHost> StartAsync(Action<IWebHostBuilder> configure)
    {
        var built = new BuiltHost();

        try
        {
            return await AlbaHost.For<Program>(builder =>
            {
                configure(builder);
                builder.ConfigureServices(services => AddEnd(services, built));
            });
        }
        catch
        {
            // Nobody else has it: Alba throws before it hands over a host
            await built.DisposeAsync();
            throw;
        }
    }

    private static void AddEnd(IServiceCollection services, BuiltHost built)
    {
        services.AddSingleton<IStartupFilter, RateLimiterEnd>();

        // All hosted services are made before the first one starts, so a start that fails has left its host here
        services.AddSingleton<IHostedService>(provider => built.Take(provider.GetRequiredService<IHost>()));
    }
}
