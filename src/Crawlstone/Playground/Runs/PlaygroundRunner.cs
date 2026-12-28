using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Search;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Search.Results;

namespace Crawlstone.Playground.Runs;

// Runs requests as the APIs do, off the circuit, which reading a page would keep from rendering and taking clicks
internal sealed class PlaygroundRunner(
    IScraper scraper, ISearcher searcher, ICrawlStarter crawls, FetchWatch watch)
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

    // Ends once the crawl is stored; its pages are fetched as those of any other job
    public Task<JobReference> StartCrawlAsync(
        CrawlRequest request, Caller caller, CancellationToken cancellationToken) =>
        Task.Run(() => crawls.StartCrawlAsync(request, caller, key: null, cancellationToken), cancellationToken);
}
