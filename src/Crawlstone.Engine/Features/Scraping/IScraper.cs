using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Scraping;

public interface IScraper
{
    /// <summary>
    /// Scrapes one page; a failure is a CrawlstoneException. `progress` tells whether its actions began, also when no
    /// answer comes, and `steps` hears when only a language model is still to come. For a page of a job the wait for
    /// that one doesn't count against the request's timeout.
    /// </summary>
    Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, ActionProgress progress, IScrapeSteps? steps,
        CancellationToken cancellationToken);
}
