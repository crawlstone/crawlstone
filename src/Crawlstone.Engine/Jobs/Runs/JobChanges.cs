using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Webhooks;
using Marten;
using Microsoft.Extensions.Options;
using Npgsql;
using Wolverine.Marten;
using Wolverine.Runtime;

namespace Crawlstone.Engine.Jobs.Runs;

/// <summary>
/// Opens the changes of jobs: each a transaction no other change of the same job runs beside.
/// </summary>
public sealed class JobChanges(
    IDocumentStore store, IWolverineRuntime wolverine, IOptionsMonitor<JobsOptions> options, ILiveFeed live,
    WebhookCalls webhooks, Ids ids, TimeProvider time)
{
    private const string TakeLock = "select pg_advisory_xact_lock(hashtextextended($1, 0))";

    /// <summary>
    /// A session whose events name <c>by</c>, or nobody when Crawlstone itself is at work.
    /// </summary>
    public IDocumentSession Open(string? by = null)
    {
        var session = store.LightweightSession();
        session.LastModifiedBy = by;

        return session;
    }

    /// <summary>
    /// The change of a job that doesn't exist yet; its first event starts it.
    /// </summary>
    public JobChange Start(IDocumentSession session, Guid jobId)
    {
        var progress = new JobProgress
        {
            Id = jobId,
            LastProgressAt = time.GetUtcNow()
        };

        return New(session, progress);
    }

    /// <summary>
    /// The job, which nobody else changes until the session ends; null when it doesn't run anymore.
    /// </summary>
    public async Task<JobChange?> LockAsync(
        IDocumentSession session, Guid jobId, CancellationToken cancellationToken)
    {
        await LockAsync(session, $"crawlstone_job:{jobId}", cancellationToken);

        var progress = await session.LoadAsync<JobProgress>(jobId, cancellationToken);

        return progress is { Status: JobStatus.Running }
            ? New(session, progress)
            : null;
    }

    public async Task LockAsync(IDocumentSession session, string name, CancellationToken cancellationToken)
    {
        await session.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(TakeLock, session.Connection);
        command.Parameters.Add(new() { Value = name });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// Cancels the job as part of its change, under the lock of its webhook lane too.
    /// </summary>
    public async Task CancelAsync(
        IDocumentSession session, JobChange change, string by, CancellationToken cancellationToken)
    {
        await LockAsync(session, WebhookLane.LockOf(change.JobId), cancellationToken);
        change.Cancel(by);
    }

    public async Task SaveAsync(JobChange change, CancellationToken cancellationToken)
    {
        await change.SaveAsync(cancellationToken);

        JobsTelemetry.Changed(change);
        if (change.CallsSender) webhooks.Call(change.JobId);
        live.Publish(new LiveUpdate(LiveTopics.Jobs, change.JobId));
        live.Publish(new LiveUpdate(LiveTopics.Job(change.JobId), change.JobId));
    }

    private JobChange New(IDocumentSession session, JobProgress progress) =>
        new(session, new MartenOutbox(wolverine, session), progress, options.CurrentValue, ids)
        {
            Now = time.GetUtcNow()
        };
}
