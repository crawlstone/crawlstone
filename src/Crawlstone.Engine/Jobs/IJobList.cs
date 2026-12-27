using Crawlstone.Engine.Jobs.Views;

namespace Crawlstone.Engine.Jobs;

/// <summary>
/// Reads the jobs for the dashboard's list, a bounded number at a time.
/// A member sees every job.
/// </summary>
public interface IJobList
{
    /// <summary>
    /// At most <c>count</c> jobs, the newest first, after the cursor of the part before.
    /// </summary>
    Task<JobRowSlice> ListAsync(JobRowFilter filter, string? cursor, int count, CancellationToken cancellationToken);

    /// <summary>
    /// How many rows of the filter would join those shown, counted up to <c>atMost</c>.
    /// </summary>
    Task<int> CountUnshownAsync(JobRowFilter filter, ShownJobs shown, int atMost, CancellationToken cancellationToken);

    /// <summary>
    /// The API keys to filter by, ordered by name.
    /// These are all keys, whoever asks: a host that must not show them lists its own.
    /// </summary>
    Task<IReadOnlyList<JobKey>> ListKeysAsync(CancellationToken cancellationToken);

    /// <summary>
    /// These jobs as they are now, in the order asked for; those that are gone are left out.
    /// It doesn't ask whose they are: a host that must not show them all passes ids of a filtered list only.
    /// </summary>
    Task<IReadOnlyList<JobRow>> ReadAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);
}
