using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Search.Results;

namespace Crawlstone.Dashboard.Playground.Runs;

/// <summary>
/// Runs what one person tries out, as the APIs do, off the circuit: reading a page would keep it from rendering.
/// A refusal is a <c>CrawlstoneException</c>.
/// </summary>
public interface IPlaygroundRuns
{
    /// <summary>
    /// Scrapes a page; <c>onStep</c> is told what is being done, on any thread.
    /// </summary>
    Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Action<RunStep> onStep, CancellationToken cancellationToken);

    Task<SearchResult> SearchAsync(SearchRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Ends once the crawl is stored; its pages are fetched as those of any other job.
    /// </summary>
    Task<JobReference> StartCrawlAsync(CrawlRequest request, CancellationToken cancellationToken);
}
