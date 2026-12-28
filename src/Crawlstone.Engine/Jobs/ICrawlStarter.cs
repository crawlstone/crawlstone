using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs;

/// <summary>
/// Starts crawls, for the dashboard as for the APIs.
/// </summary>
public interface ICrawlStarter
{
    /// <summary>
    /// Starts a crawl, or finds the one the same caller started under this key.
    /// A refusal is a <c>CrawlstoneException</c>.
    /// </summary>
    Task<JobReference> StartCrawlAsync(
        CrawlRequest request, Caller caller, JobStartKey? key, CancellationToken cancellationToken,
        JobFacade facade = JobFacade.Native);
}
