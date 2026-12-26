using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>
/// A key's crawls and batches as Firecrawl's clients read them.
/// A job of another kind is <c>not_found</c>.
/// </summary>
public interface ICompatJobs
{
    /// <summary>
    /// Reads the state of a job and its documents from the <c>skip</c> of the request on.
    /// </summary>
    Task<CompatJobStatus> GetAsync(
        JobKind kind, Guid id, HttpRequest request, Caller caller, CancellationToken cancellationToken);

    /// <summary>
    /// Lists the pages of a job that could not be fetched.
    /// </summary>
    Task<CompatJobErrors> ListErrorsAsync(
        JobKind kind, Guid id, Caller caller, CancellationToken cancellationToken);

    /// <summary>
    /// Cancels a job that runs; one that has ended is <c>not_found</c>.
    /// </summary>
    Task<CompatCancelled> CancelAsync(JobKind kind, Guid id, Caller caller, CancellationToken cancellationToken);
}
