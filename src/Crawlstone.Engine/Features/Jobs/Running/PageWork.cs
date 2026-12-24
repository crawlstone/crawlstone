using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>A page that waits for its scrape, and how far its job was when it was looked at.</summary>
public sealed record PageWork(Job Job, JobPage Page, JobProgress Progress)
{
    // The request log shows a job's pages under the key that started it
    public Caller Caller => new(CallerKind.Job, Job.KeyId, Job.StartedBy ?? "Job");

    public bool IsStart => Page.IsStartOf(Job);

    // It was under way when an instance ended without a word, and may be the reason
    public bool IsSuspect => Page.Starts > 0;
}
