using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>What the page of one job reads and does. A member of the dashboard sees every job.</summary>
public interface IJobDetail
{
    /// <summary>Null when there is no such job.</summary>
    Task<JobDetails?> ReadAsync(Guid jobId, CancellationToken cancellationToken);

    /// <summary>Pages in order of discovery, those after an ordinal.</summary>
    Task<JobPageSlice> ListPagesAsync(
        Guid jobId, JobPageState? state, int? after, int count, CancellationToken cancellationToken);

    /// <summary>How many pages the job has by now, at most as many as its limit allows.</summary>
    Task<int> CountPagesAsync(Guid jobId, CancellationToken cancellationToken);

    /// <summary>How many pages the reader lacks, counted up to `atMost`.</summary>
    Task<int> CountUnshownPagesAsync(
        Guid jobId, JobPageState? state, ShownPages shown, int atMost, CancellationToken cancellationToken);

    /// <summary>The rows of these pages as they are now.</summary>
    Task<IReadOnlyList<JobPageRow>> ReadPagesAsync(
        Guid jobId, IReadOnlyCollection<Guid> pageIds, CancellationToken cancellationToken);

    /// <summary>Null when the job has no such page.</summary>
    Task<JobPageContent?> ReadPageAsync(Guid jobId, Guid pageId, CancellationToken cancellationToken);

    Task<DeliveryList> ListDeliveriesAsync(Guid jobId, CancellationToken cancellationToken);

    /// <summary>Cancels and answers how the job ended, which may be on its own.</summary>
    Task<JobStatus?> CancelAsync(Guid jobId, Caller caller, CancellationToken cancellationToken);

    Task<RunAgainPlan> PlanRunAgainAsync(Guid jobId, CancellationToken cancellationToken);

    Task<RunAgainResult> RunAgainAsync(Guid jobId, Caller caller, CancellationToken cancellationToken);
}
