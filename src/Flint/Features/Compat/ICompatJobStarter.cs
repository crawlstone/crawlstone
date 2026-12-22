using Flint.Features.Compat.Responses;
using Flint.Infrastructure.Callers;

namespace Flint.Features.Compat;

/// <summary>Starts the jobs a Firecrawl client asked for.</summary>
public interface ICompatJobStarter
{
    Task<CompatJobStarted> StartCrawlAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken);

    Task<CompatJobStarted> StartBatchAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
