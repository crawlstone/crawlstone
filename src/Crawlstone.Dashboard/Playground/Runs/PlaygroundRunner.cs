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

namespace Crawlstone.Dashboard.Playground.Runs;

/// <summary>
/// Hands requests straight to the Engine.
/// </summary>
public sealed class PlaygroundRunner(
    IScraper scraper, ISearcher searcher, ICrawlStarter crawls, FetchWatch watch)
{
    /// <summary>
    /// The runs in the name of this caller.
    /// </summary>
    public IPlaygroundRuns For(Caller caller) => new CallerRuns(this, caller);

    internal Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, Action<RunStep> onStep, CancellationToken cancellationToken) =>
        Task.Run(
            () => watch.RunAsync("scrape", onStep, () => scraper.ScrapeAsync(request, caller, cancellationToken)),
            cancellationToken);

    // The pages of the hits are fetched at the same time, so none of their steps is the search's
    internal Task<SearchResult> SearchAsync(
        SearchRequest request, Caller caller, CancellationToken cancellationToken) =>
        Task.Run(() => searcher.SearchAsync(request, caller, cancellationToken), cancellationToken);

    internal Task<JobReference> StartCrawlAsync(
        CrawlRequest request, Caller caller, CancellationToken cancellationToken) =>
        Task.Run(() => crawls.StartCrawlAsync(request, caller, key: null, cancellationToken), cancellationToken);

    private sealed class CallerRuns(PlaygroundRunner runner, Caller caller) : IPlaygroundRuns
    {
        public Task<ScrapeResult> ScrapeAsync(
            ScrapeRequest request, Action<RunStep> onStep, CancellationToken cancellationToken) =>
            runner.ScrapeAsync(request, caller, onStep, cancellationToken);

        public Task<SearchResult> SearchAsync(SearchRequest request, CancellationToken cancellationToken) =>
            runner.SearchAsync(request, caller, cancellationToken);

        public Task<JobReference> StartCrawlAsync(CrawlRequest request, CancellationToken cancellationToken) =>
            runner.StartCrawlAsync(request, caller, cancellationToken);
    }
}
