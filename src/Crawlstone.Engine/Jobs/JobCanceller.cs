using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.Webhooks;

namespace Crawlstone.Engine.Jobs;

/// <summary>
/// Cancels jobs.
/// What was fetched until then stays readable.
/// </summary>
public sealed class JobCanceller(JobReader reader, JobChanges changes, RunningPages running)
{
    /// <summary>
    /// Cancels the caller's job and returns how it ended.
    /// A job that has ended stays as it is.
    /// </summary>
    public async Task<JobSummary> CancelAsync(Guid id, Caller caller, CancellationToken cancellationToken)
    {
        await reader.GetOwnAsync(id, caller, cancellationToken);
        await EndAsync(id, caller.Name, cancellationToken);

        // Only now: a fetch that stops earlier would find its page still open
        running.Cancel(id);

        return await reader.GetAsync(id, caller, cancellationToken);
    }

    private async Task EndAsync(Guid id, string by, CancellationToken cancellationToken)
    {
        await using var session = changes.Open(by);
        var change = await changes.LockAsync(session, id, cancellationToken);
        if (change is null) return;

        await changes.LockAsync(session, WebhookLane.LockOf(id), cancellationToken);
        change.Cancel(by);
        await changes.SaveAsync(change, cancellationToken);
    }
}
