using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Features.Playground.Runs;

namespace Crawlstone.Features.Playground;

/// <summary>
/// Runs a request as the APIs do. Reading a page takes a processor for a while, so none of it runs on the circuit,
/// which would neither render nor take a click meanwhile.
/// </summary>
internal sealed class PlaygroundRunner(IScraper scraper, ISearcher searcher, FetchWatch watch)
{
    public Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, Action<RunStep> onStep, CancellationToken cancellationToken) =>
        Task.Run(
            () => watch.RunAsync("scrape", onStep, () => scraper.ScrapeAsync(request, caller, cancellationToken)),
            cancellationToken);

    // The pages of the hits are fetched at the same time, so none of their steps is the search's
    public Task<SearchResult> SearchAsync(
        SearchRequest request, Caller caller, CancellationToken cancellationToken) =>
        Task.Run(() => searcher.SearchAsync(request, caller, cancellationToken), cancellationToken);
}
