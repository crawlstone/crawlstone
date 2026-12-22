using Flint.Infrastructure.Callers;

namespace Flint.Features.Jobs.Running;

/// <summary>A page that waits for its scrape.</summary>
public sealed record PageWork(Job Job, JobPage Page)
{
    // The request log shows a job's pages under the key that started it
    public Caller Caller => new(CallerKind.Job, Job.KeyId, Job.StartedBy ?? "Job");
}
