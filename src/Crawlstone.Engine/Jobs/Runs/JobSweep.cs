using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Webhooks;
using Marten;
using Marten.Patching;

namespace Crawlstone.Engine.Jobs.Runs;

/// <summary>
/// Brings back jobs whose messages got lost, and deletes the pages of those that have expired.
/// It runs on every instance, and twice does no harm.
/// </summary>
public sealed class JobSweep(
    IDocumentStore store, JobChanges changes, RunningPages running, IBlobStore blobs, TimeProvider time,
    ILogger<JobSweep> logger)
    : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    public static readonly TimeSpan Silence = TimeSpan.FromMinutes(10);

    private const int PagesAtOnce = 500;

    public async Task SweepAsync(CancellationToken cancellationToken)
    {
        foreach (var jobId in await FindSilentAsync(cancellationToken))
        {
            await TryAsync(jobId, ReviveAsync, cancellationToken);
        }

        foreach (var jobId in await FindExpiredAsync(cancellationToken))
        {
            await TryAsync(jobId, DeletePagesAsync, cancellationToken);
        }

        await DeleteFingerprintsAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await SweepAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "The jobs can't be swept, the next round tries again");
            }
        }
    }

    // One job that can't be helped must not keep the others waiting
    private async Task TryAsync(
        Guid jobId, Func<Guid, CancellationToken, Task> work, CancellationToken cancellationToken)
    {
        try
        {
            await work(jobId, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "The job {JobId} can't be swept, the next round tries again", jobId);
        }
    }

    private async Task<IReadOnlyList<Guid>> FindSilentAsync(CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var active = await session
            .Query<JobProgress>()
            .Where(progress => progress.Status == JobStatus.Running)
            .ToListAsync(cancellationToken);

        JobsTelemetry.RecordActive(active.Count);

        return
        [
            .. active
                .Where(IsSilent)
                .Select(progress => progress.Id)
        ];
    }

    private bool IsSilent(JobProgress progress) =>
        progress.LastProgressAt <= time.GetUtcNow() - Silence && !running.HasAny(progress.Id);

    // Saving it counts as progress, so the next round leaves the job alone
    private async Task ReviveAsync(Guid jobId, CancellationToken cancellationToken)
    {
        await using var session = changes.Open();
        var change = await changes.LockAsync(session, jobId, cancellationToken);
        if (change is null || !IsSilent(change.Progress)) return;

        // Its pages wait behind those of other jobs, or another instance is at work on them
        if (await JobMessages.AreOpenAsync(session.Connection!, jobId, cancellationToken)) return;

        var job = await session.LoadAsync<Job>(jobId, cancellationToken);
        var lost = await session
            .Query<JobPage>()
            .Where(page => page.JobId == jobId && page.State == JobPageState.Dispatched)
            .ToListAsync(cancellationToken);

        logger.LogWarning("The job {JobId} stood still, {Count} of its pages are sent again", jobId, lost.Count);

        foreach (var page in lost)
        {
            await change.SendAsync(page);
        }

        await change.AdvanceAsync(JobRequests.ConcurrencyOf(job!.Request), cancellationToken);
        await changes.SaveAsync(change, cancellationToken);
    }

    private async Task<IReadOnlyList<Guid>> FindExpiredAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        await using var session = store.QuerySession();

        return await session
            .Query<JobProgress>()
            .Where(progress => progress.PagesExpireAt <= now)
            .Select(progress => progress.Id)
            .ToListAsync(cancellationToken);
    }

    private async Task DeletePagesAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var isLast = false;

        while (!isLast)
        {
            isLast = await DeleteNextAsync(jobId, cancellationToken);
        }
    }

    // The mark goes with the last pages, so a sweep that is interrupted is taken up by the next one
    private async Task<bool> DeleteNextAsync(Guid jobId, CancellationToken cancellationToken)
    {
        await using var session = changes.Open();
        var pages = await session
            .Query<JobPage>()
            .Where(page => page.JobId == jobId)
            .Take(PagesAtOnce)
            .ToListAsync(cancellationToken);

        foreach (var page in pages)
        {
            await DeleteAsync(session, page, cancellationToken);
        }

        var isLast = pages.Count < PagesAtOnce;

        if (isLast)
        {
            // Or a delivery that is recorded right now brings its rows back, and nobody deletes them again
            await changes.LockAsync(session, WebhookLane.LockOf(jobId), cancellationToken);

            // An event that still waits would tell of pages that are gone
            session.Delete<WebhookLane>(jobId);
            session.DeleteWhere<WebhookDelivery>(delivery => delivery.JobId == jobId);

            session.Patch<JobProgress>(jobId).Set(progress => progress.PagesExpireAt, null);
        }

        await session.SaveChangesAsync(cancellationToken);
        return isLast;
    }

    private async Task DeleteAsync(IDocumentSession session, JobPage page, CancellationToken cancellationToken)
    {
        if (page.ResultBlob is { } blob) await blobs.DeleteAsync(session, blob, cancellationToken);

        foreach (var file in page.Files)
        {
            await blobs.DeleteAsync(session, file, cancellationToken);
        }

        session.Delete(page);
    }

    private async Task DeleteFingerprintsAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        await using var session = changes.Open();

        session.DeleteWhere<JobStartFingerprint>(fingerprint => fingerprint.ExpiresAt <= now);
        await session.SaveChangesAsync(cancellationToken);
    }
}
