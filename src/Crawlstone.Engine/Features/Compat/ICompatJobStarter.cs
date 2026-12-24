using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>Starts the jobs a Firecrawl client asked for.</summary>
public interface ICompatJobStarter
{
    Task<CompatJobStarted> StartCrawlAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken);

    Task<CompatJobStarted> StartBatchAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
