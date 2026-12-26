using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>
/// Starts the jobs a Firecrawl client asked for.
/// </summary>
public interface ICompatJobStarter
{
    /// <summary>
    /// Starts the crawl the body of the request asks for.
    /// </summary>
    Task<CompatJobStarted> StartCrawlAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken);

    /// <summary>
    /// Starts the batch scrape the body of the request asks for, or adds to a running one.
    /// </summary>
    Task<CompatJobStarted> StartBatchAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
