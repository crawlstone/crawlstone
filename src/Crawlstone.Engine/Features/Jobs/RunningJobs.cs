using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>Tells the activity page which jobs run.</summary>
internal sealed class RunningJobs(JobReader jobs) : IRunningJobs
{
    private static readonly Caller Dashboard = new(CallerKind.User, null, "Dashboard");

    public async Task<IReadOnlyList<RunningJob>> ListAsync(int most, CancellationToken cancellationToken)
    {
        var filter = new JobFilter(Status: JobStatus.Running, Limit: most);
        var running = await jobs.ListAsync(filter, Dashboard, cancellationToken);

        return [.. running.Items.Select(RunningJobOf)];
    }

    private static RunningJob RunningJobOf(JobSummary job) =>
        new(
            Id: job.Id,
            Kind: job.Kind is JobKind.Crawl ? RequestKind.Crawl : RequestKind.Batch,
            Host: job.Url?.Host,
            Done: job.Completed + job.Failed,
            Total: job.Total);
}
