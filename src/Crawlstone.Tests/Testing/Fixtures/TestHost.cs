using Crawlstone.Engine;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Crawlstone.Tests.Testing.Fixtures;

// Starts a host that is gone from memory once it ended, or once its start failed
public static class TestHost
{
    // The real Program
    public static Task<IAlbaHost> StartAsync(Action<IWebHostBuilder> configure) =>
        StartAsync(built => AlbaHost.For<Program>(builder =>
        {
            configure(builder);
            builder.ConfigureServices(services => AddEnd(services, built));
        }));

    // The Engine alone, in Production and with no settings but these
    public static Task<IAlbaHost> StartEngineAsync(
        Action<IWebHostBuilder> configureSettings, Action<IServiceCollection> configureServices) =>
        StartAsync(built =>
        {
            var builder = CreateBareBuilder();
            configureSettings(builder.WebHost);
            builder.AddCrawlstoneEngine();
            configureServices(builder.Services);
            AddEnd(builder.Services, built);

            return AlbaHost.For(builder, app => app.MapCrawlstoneEngine());
        });

    // Without the dashboard's appsettings.json, which lies beside the tests, and without the machine's environment
    private static WebApplicationBuilder CreateBareBuilder()
    {
        var options = new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        };

        var builder = WebApplication.CreateBuilder(options);
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection();

        return builder;
    }

    private static async Task<IAlbaHost> StartAsync(Func<BuiltHost, Task<IAlbaHost>> start)
    {
        var built = new BuiltHost();

        try
        {
            return await start(built);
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
