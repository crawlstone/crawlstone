using Crawlstone.Components.Playground;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Search;
using Crawlstone.Dashboard.Playground;
using Crawlstone.Ui.Overlays.Toasts;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Playground.Support;

// The page over a scraper and a searcher that answer as the test says, and a held clock
public abstract class PlaygroundPageTestBase : ComponentTestBase
{
    protected const string Person = "Anna Gruber";

    protected StubScraper Scraper { get; } = new();

    protected StubSearcher Searcher { get; } = new();

    protected StubCrawlStarter Crawls { get; } = new();

    protected StubProxyPresence Proxies { get; } = new();

    internal StubExtractor Extractor { get; } = new();

    protected FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero));

    protected PlaygroundTestData Playground => Data.Of<PlaygroundTestData>();

    protected object? FocusedLast => JSInterop.Invocations["focusFirst"].Last().Arguments[0];

    protected NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    // In the constructor, so a test may use the navigation manager before it renders
    protected PlaygroundPageTestBase()
    {
        AddAuthorization().SetAuthorized(Person);
        Services.AddSingleton<IScraper>(Scraper);
        Services.AddSingleton<ISearcher>(Searcher);
        Services.AddSingleton<ICrawlStarter>(Crawls);
        Services.AddSingleton<IPageExtractors>(new StubExtractors(Extractor));
        Services.AddSingleton<IProxyPresence>(Proxies);
        Services.AddSingleton<TimeProvider>(Clock);
        Services.AddSingleton<ToastService>();
        Services.AddPlayground();
        Services.AddValidatorsFromAssemblyContaining<Program>(ServiceLifetime.Singleton, includeInternalTypes: true);
    }

    protected IRenderedComponent<PlaygroundPage> RenderPage(string query = "")
    {
        Navigation.NavigateTo($"/playground{query}");
        return Render<PlaygroundPage>();
    }

    protected async Task<IRenderedComponent<PlaygroundPage>> StartScrapeAsync(string query = "")
    {
        var cut = RenderPage($"?url={Uri.EscapeDataString(Playground.Address)}{query}");
        cut.Submit();
        await Scraper.Arrived.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);

        return cut;
    }

    protected async Task<IRenderedComponent<PlaygroundPage>> ScrapeAsync(ScrapeResult result, string query = "")
    {
        var cut = await StartScrapeAsync(query);
        Scraper.Answer(result);
        await cut.WaitForElementAsync(".scraped");
        await cut.WaitForAssertionAsync(() => cut.FindAll(".scraped .skeleton").Should().BeEmpty());

        return cut;
    }

    protected async Task<IRenderedComponent<PlaygroundPage>> FailAsync(Exception failure, string query = "")
    {
        var cut = await StartScrapeAsync(query);
        Scraper.Fail(failure);
        await cut.WaitForElementAsync(".problem");

        return cut;
    }

    protected async Task<IRenderedComponent<PlaygroundPage>> SearchAsync(string query = "")
    {
        var cut = RenderPage($"?tab=search&q={Uri.EscapeDataString(Playground.Query)}{query}");
        cut.Submit();
        await cut.WaitForElementAsync(".found, .problem");

        return cut;
    }
}
