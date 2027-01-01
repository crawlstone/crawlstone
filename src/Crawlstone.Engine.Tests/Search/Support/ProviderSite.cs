using Crawlstone.Engine.Search;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Providers;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Search.Support;

// The adapters with the HTTP clients of the app, against a site on the loopback address
internal sealed class ProviderSite : IAsyncDisposable
{
    private readonly ServiceProvider _services;

    private ProviderSite(TestSite site, string key)
    {
        var services = new ServiceCollection();
        services.AddSearch();

        Site = site;
        _services = services.BuildServiceProvider();
        SearXngOptions = new(new() { BaseUrl = $"http://127.0.0.1:{site.Port}" });
        BraveOptions = new(new() { ApiKey = key });
        SerperOptions = new(new() { ApiKey = key });
        LitescrapeOptions = new(new() { ApiKey = key });
    }

    public static DateTimeOffset Now { get; } = new(2026, 11, 20, 8, 0, 0, TimeSpan.Zero);

    public TestSite Site { get; }

    public SiteHost Loopback => Site.Host("127.0.0.1");

    public OptionsMonitorStub<SearXngOptions> SearXngOptions { get; }

    private OptionsMonitorStub<BraveOptions> BraveOptions { get; }

    private OptionsMonitorStub<SerperOptions> SerperOptions { get; }

    private OptionsMonitorStub<LitescrapeOptions> LitescrapeOptions { get; }

    public FakeTimeProvider Clock { get; } = new(Now);

    // One, since it remembers which engines answer
    public SearXngProvider SearXng => field ??= new(Clients, SearXngOptions, Clock);

    public BraveProvider Brave => new(Clients, BraveOptions, Endpoints);

    public SerperProvider Serper => new(Clients, SerperOptions, Endpoints);

    public LitescrapeProvider Litescrape => new(Clients, LitescrapeOptions, Endpoints);

    private IHttpClientFactory Clients => _services.GetRequiredService<IHttpClientFactory>();

    private IOptions<SearchEndpoints> Endpoints => Microsoft.Extensions.Options.Options.Create(new SearchEndpoints
    {
        Brave = new($"http://127.0.0.1:{Site.Port}/brave/"),
        Serper = new($"http://127.0.0.1:{Site.Port}/serper/"),
        Litescrape = new($"http://127.0.0.1:{Site.Port}/litescrape/")
    });

    public static async Task<ProviderSite> StartAsync(string key)
    {
        var site = new TestSite();
        await site.StartAsync();

        return new(site, key);
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await Site.DisposeAsync();
    }
}
