using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;

namespace Crawlstone.Engine.Jobs.Runs;

/// <summary>
/// A page that waits for its scrape, with its job as it was when looked at.
/// </summary>
/// <param name="Job">The job of the page.</param>
/// <param name="Page">The page to scrape.</param>
/// <param name="Progress">How far the job was.</param>
public sealed record PageWork(Job Job, JobPage Page, JobProgress Progress)
{
    /// <summary>
    /// Who the request log shows the page's scrape under: whoever started the job.
    /// </summary>
    public Caller Caller => new(CallerKind.Job, Job.KeyId, Job.StartedBy ?? "Job", Job.Id, Page.Id);

    /// <summary>
    /// Whether a language model will be asked about the page.
    /// </summary>
    public bool AsksModel { get; init; }

    /// <summary>
    /// Who brought that model, <c>null</c> for the server's own.
    /// </summary>
    public string? ModelOwner { get; init; }

    /// <summary>
    /// Whether the page is the start of a crawl.
    /// </summary>
    public bool IsStart => Page.IsStartOf(Job);

    /// <summary>
    /// Whether an instance ended while it worked on the page, which may be the reason.
    /// </summary>
    public bool IsSuspect => Page.Starts > 0;
}
