using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.ValueObjects;
using Marten;

namespace Crawlstone.Engine.Jobs.Runs;

/// <summary>
/// Stops what this instance fetches for a job that ended on another one.
/// </summary>
public sealed class JobWatch(
    IDocumentStore store, RunningPages running, TimeProvider time, ILogger<JobWatch> logger)
    : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await StopEndedAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "The jobs under way can't be checked, the next round tries again");
            }
        }
    }

    private async Task StopEndedAsync(CancellationToken cancellationToken)
    {
        var jobs = running.Jobs;
        if (jobs.Count == 0) return;

        foreach (var jobId in await FindEndedAsync(jobs, cancellationToken))
        {
            running.Cancel(jobId);
        }
    }

    private async Task<IReadOnlyList<Guid>> FindEndedAsync(
        IReadOnlyCollection<Guid> jobs, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();

        return await session
            .Query<JobProgress>()
            .Where(progress => progress.Id.IsOneOf(jobs.ToArray()) && progress.Status != JobStatus.Running)
            .Select(progress => progress.Id)
            .ToListAsync(cancellationToken);
    }
}
