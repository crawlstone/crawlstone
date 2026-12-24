using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Features.Searching.Providers;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Searching.Support;

// The three adapters with the HTTP clients of the app, against a site on the loopback address
internal sealed class ProviderSite : IAsyncDisposable
{
    private readonly ServiceProvider _services;

    private ProviderSite(TestSite site, SearchOptions options)
    {
        var services = new ServiceCollection();
        services.AddSearching();

        Site = site;
        _services = services.BuildServiceProvider();
        Options = new(options);
    }

    public static DateTimeOffset Now { get; } = new(2026, 11, 20, 8, 0, 0, TimeSpan.Zero);

    public TestSite Site { get; }

    public SiteHost Loopback => Site.Host("127.0.0.1");

    public OptionsMonitorStub<SearchOptions> Options { get; }

    public SearXngProvider SearXng => new(Clients, Options, new FakeTimeProvider(Now));

    public BraveProvider Brave => new(Clients, Options, Endpoints);

    public SerperProvider Serper => new(Clients, Options, Endpoints);

    private IHttpClientFactory Clients => _services.GetRequiredService<IHttpClientFactory>();

    private IOptions<SearchEndpoints> Endpoints => Microsoft.Extensions.Options.Options.Create(new SearchEndpoints
    {
        Brave = new($"http://127.0.0.1:{Site.Port}/brave/"),
        Serper = new($"http://127.0.0.1:{Site.Port}/serper/")
    });

    public static async Task<ProviderSite> StartAsync(string key)
    {
        var site = new TestSite();
        await site.StartAsync();

        var options = new SearchOptions
        {
            SearXng = new() { BaseUrl = $"http://127.0.0.1:{site.Port}" },
            Brave = new() { ApiKey = key },
            Serper = new() { ApiKey = key }
        };

        return new(site, options);
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await Site.DisposeAsync();
    }
}
