using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Browsing;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Support;

// The host with its Chrome, and a body limit a test page can exceed
public sealed class BrowserFixture(PostgresServer server) : FixtureBase(server)
{
    public const int MaxBodyMegabytes = 1;

    internal TestProxies Proxies { get; } = new();

    protected override void Configure(IWebHostBuilder builder)
    {
        builder.UseSetting(ChromeOptions.EnvironmentVariable, TestChrome.Path);
        builder.UseSetting(
            $"Fetch:{nameof(FetchingOptions.MaxBodyMegabytes)}",
            $"{MaxBodyMegabytes}");

        builder.ConfigureServices(services => services.AddSingleton<IEgressProxies>(Proxies));
    }
}
