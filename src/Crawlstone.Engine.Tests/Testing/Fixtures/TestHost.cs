using Crawlstone.Engine;
using Crawlstone.Engine.Infrastructure.Security.DataProtection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Crawlstone.Engine.Tests.Testing.Fixtures;

// Starts a host that is gone from memory once it ended, or once its start failed
public static class TestHost
{
    private const string EncryptionKey = $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.Key)}";

    // The Engine alone, in Production unless the test says otherwise, with no settings but the test's
    public static Task<IAlbaHost> StartAsync(Action<IWebHostBuilder> configure) =>
        StartAsync(built =>
        {
            var setup = new HostSetup();

            // Production encrypts the key ring; a test sets its own over it
            setup.UseSetting(EncryptionKey, "a-random-text-of-at-least-32-characters");
            configure(setup);

            var builder = CreateBareBuilder(setup);
            builder.AddCrawlstoneEngine();
            setup.Services.ForEach(configureServices => configureServices(builder.Services));
            AddEnd(builder.Services, built);

            return AlbaHost.For(builder, app => app.MapCrawlstoneEngine());
        });

    // Without any appsettings.json and without the machine's environment
    private static WebApplicationBuilder CreateBareBuilder(HostSetup setup)
    {
        var options = new WebApplicationOptions
        {
            EnvironmentName = setup.GetSetting(WebHostDefaults.EnvironmentKey) ?? Environments.Production
        };

        var builder = WebApplication.CreateBuilder(options);
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection();

        foreach (var (key, value) in setup.Settings)
        {
            if (key != WebHostDefaults.EnvironmentKey) builder.WebHost.UseSetting(key, value);
        }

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
