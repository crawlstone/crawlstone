using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// The host with its Chrome, and a body limit a test page can exceed
public sealed class BrowserFixture(PostgresServer server) : FixtureBase(server)
{
    public const int MaxBodyMegabytes = 1;

    internal TestProxies Proxies { get; } = new();

    protected override void Configure(IWebHostBuilder builder)
    {
        builder.UseSetting(ChromeOptions.EnvironmentVariable, TestChrome.Path);
        builder.UseSetting(
            RuntimeSettingsRegistration.KeyOf($"Fetching:{nameof(FetchingOptions.MaxBodyMegabytes)}"),
            $"{MaxBodyMegabytes}");

        builder.ConfigureServices(services => services.AddSingleton<IEgressProxies>(Proxies));
    }
}
