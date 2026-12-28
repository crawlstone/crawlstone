using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Scrape;

/// <summary>
/// Scrapes pages.
/// </summary>
public interface IScraper
{
    /// <summary>
    /// Scrapes one page; a failure is a <c>CrawlstoneException</c>.
    /// <paramref name="progress"/> tells whether the page's actions began, also when no answer comes.
    /// <paramref name="steps"/> hears when only a language model is still to come.
    /// For a page of a job, the wait for that model doesn't count against the request's timeout.
    /// </summary>
    Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, ActionProgress progress, IScrapeSteps? steps,
        CancellationToken cancellationToken);
}
