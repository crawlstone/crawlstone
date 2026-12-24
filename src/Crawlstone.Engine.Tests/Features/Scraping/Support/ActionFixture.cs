using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Features.Scraping.Support;

// A host with a Chrome, whose actions give up sooner
public sealed class ActionFixture(PostgresServer server) : FixtureBase(server)
{
    public const int ActionSeconds = 5;

    internal TestProxies Proxies { get; } = new();

    // Its first start would count against the time of the first scrape, and take most of it on a busy machine
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        var pool = Host.Services.GetRequiredService<BrowserPool>();
        using var lease = await pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), CancellationToken.None);
    }

    protected override void Configure(IWebHostBuilder builder)
    {
        base.Configure(builder);
        builder.UseSetting(ChromeOptions.EnvironmentVariable, TestChrome.Path);
        builder.UseSetting(RuntimeSettingsRegistration.KeyOf("Browser:ActionTimeoutSeconds"), $"{ActionSeconds}");
        builder.ConfigureServices(services => services.AddSingleton<IEgressProxies>(Proxies));
    }
}
