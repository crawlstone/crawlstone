using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>
/// A key's crawls and batches as Firecrawl's clients read them. A job of another kind is `not_found`.
/// </summary>
public interface ICompatJobs
{
    /// <summary>The state and the documents from the `skip` of the request on.</summary>
    Task<CompatJobStatus> GetAsync(
        JobKind kind, Guid id, HttpRequest request, Caller caller, CancellationToken cancellationToken);

    Task<CompatJobErrors> ListErrorsAsync(
        JobKind kind, Guid id, Caller caller, CancellationToken cancellationToken);

    /// <summary>Cancels a job that runs; one that has ended is `not_found`.</summary>
    Task<CompatCancelled> CancelAsync(JobKind kind, Guid id, Caller caller, CancellationToken cancellationToken);
}
