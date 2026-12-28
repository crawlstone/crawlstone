using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Views;

namespace Crawlstone.Engine.Jobs;

/// <summary>
/// What the page of one job reads and does.
/// A member of the dashboard sees every job.
/// A host that shows jobs to several parties checks <see cref="JobDetails.KeyId"/> first, since the other methods
/// don't ask whose the job is.
/// </summary>
public interface IJobDetail
{
    /// <summary>
    /// The job, <c>null</c> when there is none.
    /// </summary>
    Task<JobDetails?> ReadAsync(Guid jobId, CancellationToken cancellationToken);

    /// <summary>
    /// At most <c>count</c> pages in order of discovery, those after the ordinal <c>after</c>.
    /// </summary>
    Task<JobPageSlice> ListPagesAsync(
        Guid jobId, JobPageState? state, int? after, int count, CancellationToken cancellationToken);

    /// <summary>
    /// How many pages the job has now.
    /// </summary>
    Task<int> CountPagesAsync(Guid jobId, CancellationToken cancellationToken);

    /// <summary>
    /// How many pages the reader lacks, counted up to <c>atMost</c>.
    /// </summary>
    Task<int> CountUnshownPagesAsync(
        Guid jobId, JobPageState? state, ShownPages shown, int atMost, CancellationToken cancellationToken);

    /// <summary>
    /// The rows of these pages as they are now.
    /// </summary>
    Task<IReadOnlyList<JobPageRow>> ReadPagesAsync(
        Guid jobId, IReadOnlyCollection<Guid> pageIds, CancellationToken cancellationToken);

    /// <summary>
    /// What one page brought, <c>null</c> when the job has no such page.
    /// </summary>
    Task<JobPageContent?> ReadPageAsync(Guid jobId, Guid pageId, CancellationToken cancellationToken);

    /// <summary>
    /// The latest events of the job's webhook.
    /// </summary>
    Task<DeliveryList> ListDeliveriesAsync(Guid jobId, CancellationToken cancellationToken);

    /// <summary>
    /// Cancels the job and returns how it ended, which may be on its own; <c>null</c> when there is no job.
    /// </summary>
    Task<JobStatus?> CancelAsync(Guid jobId, Caller caller, CancellationToken cancellationToken);

    /// <summary>
    /// What running the job again would do, or why it cannot; it starts nothing.
    /// </summary>
    Task<RunAgainPlan> PlanRunAgainAsync(Guid jobId, CancellationToken cancellationToken);

    /// <summary>
    /// Starts a new job with the request of this one.
    /// </summary>
    Task<RunAgainResult> RunAgainAsync(Guid jobId, Caller caller, CancellationToken cancellationToken);
}
