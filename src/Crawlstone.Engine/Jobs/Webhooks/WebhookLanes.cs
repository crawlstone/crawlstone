using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Marten;

namespace Crawlstone.Engine.Jobs.Webhooks;

// Each step is a transaction under the lane's lock, and none is open while something is sent
internal sealed class WebhookLanes(
    IDocumentStore store, JobChanges changes, ILiveFeed live, Ids ids, TimeProvider time,
    ILogger<WebhookLanes> logger)
{
    // How long a batch may take before another instance takes it for lost and sends it again
    public static readonly TimeSpan LongestHold = TimeSpan.FromSeconds(30);

    // The jobs whose lane nobody holds and that doesn't rest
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

    // What is due now, for the caller alone; null when there is nothing for it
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

    // Records the results of a batch, unless someone else has the lane by now, and frees it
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
