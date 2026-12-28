using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Summary;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Views;

// Tells the activity page which jobs run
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
