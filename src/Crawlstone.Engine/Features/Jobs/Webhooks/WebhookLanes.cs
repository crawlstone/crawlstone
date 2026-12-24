using Crawlstone.Engine.Features.Jobs.Running;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Engine.Infrastructure.Persistence;
using Marten;

namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// Hands out what a job has to deliver and records what came of it, each in a transaction under the lane's lock. None
/// is open while something is sent.
/// </summary>
internal sealed class WebhookLanes(
    IDocumentStore store, JobChanges changes, ILiveFeed live, Ids ids, TimeProvider time,
    ILogger<WebhookLanes> logger)
{
    /// <summary>How long a batch may take before another instance takes it for lost and sends it again.</summary>
    public static readonly TimeSpan LongestHold = TimeSpan.FromSeconds(30);

    /// <summary>The jobs whose lane nobody holds and that doesn't rest.</summary>
    public async Task<IReadOnlyList<Guid>> ListFreeAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        await using var session = store.QuerySession();
        var lanes = await session
            .Query<WebhookLane>()
            .ToListAsync(cancellationToken);

        return
        [
            .. lanes
                .Where(lane => lane.IsFree(now))
                .Select(lane => lane.Id)
        ];
    }

    /// <summary>What is due now, for the caller alone; null when there is nothing for it.</summary>
    public async Task<WebhookBatch?> TakeAsync(Guid jobId, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        var now = time.GetUtcNow();
        var change = await OpenAsync(session, jobId, now, cancellationToken);
        if (change is null || !change.Lane.IsFree(now)) return null;

        if (change.Lane.IsCancelled)
        {
            var hasEnd = await change.DropAsync(cancellationToken);
            Report(jobId, change.Loss);

            return hasEnd
                ? await TakeAsync(jobId, cancellationToken)
                : null;
        }

        // Before its deliveries, which are all there once it has ended
        var progress = await session.LoadAsync<JobProgress>(jobId, cancellationToken);
        var due = await change.FindDueAsync(cancellationToken);

        if (due.Count == 0)
        {
            if (progress?.Status is not JobStatus.Running) await change.CloseAsync(cancellationToken);
            return null;
        }

        var job = await session.LoadAsync<Job>(jobId, cancellationToken);
        var batch = new WebhookBatch(ids.New(), job!, due);
        await change.TakeAsync(batch.Hold, now + LongestHold, cancellationToken);

        return batch;
    }

    /// <summary>Records the results of a batch, unless someone else has the lane by now, and frees it.</summary>
    public async Task SettleAsync(
        WebhookBatch batch, IReadOnlyList<WebhookResult> results, CancellationToken cancellationToken)
    {
        var jobId = batch.Job.Id;
        await using var session = store.LightweightSession();
        var change = await OpenAsync(session, jobId, time.GetUtcNow(), cancellationToken);
        if (change?.Lane.Hold != batch.Hold) return;

        var settled = await change.SettleAsync(batch.Deliveries, results, cancellationToken);

        LogGivenUp(jobId, settled);
        if (change.IsHeldUp)
            logger.LogWarning("The events of job {JobId} wait: {Reason}", jobId, WebhookClient.NoSecret);

        // Those that wait for a secret were not tried
        JobsTelemetry.Delivered(
        [
            .. settled.Where(delivery => delivery is not { State: WebhookDeliveryState.Pending, Error: not null })
        ]);
        Report(jobId, change.Loss);
    }

    private void Report(Guid jobId, WebhookLoss? loss)
    {
        if (loss is not null)
        {
            JobsTelemetry.GivenUp(loss.Count);
            logger.LogWarning(
                "Gave up {Count} waiting events of job {JobId}: {Reason}", loss.Count, jobId, loss.Reason);
        }

        live.Publish(new LiveUpdate(LiveTopics.Job(jobId), jobId));
    }

    // The lane, which nobody else changes until the session ends; null when the job has none
    private async Task<WebhookLaneChange?> OpenAsync(
        IDocumentSession session, Guid jobId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await changes.LockAsync(session, WebhookLane.LockOf(jobId), cancellationToken);
        var lane = await session.LoadAsync<WebhookLane>(jobId, cancellationToken);

        return lane is null
            ? null
            : new WebhookLaneChange(session, lane, now);
    }

    private void LogGivenUp(Guid jobId, IReadOnlyList<WebhookDelivery> settled)
    {
        foreach (var delivery in settled.Where(delivery => delivery.State is WebhookDeliveryState.GivenUp))
        {
            // Why stands in the row, since it can name the receiver
            logger.LogWarning("Gave up delivery {DeliveryId} of job {JobId}", delivery.Id, jobId);
        }
    }
}
