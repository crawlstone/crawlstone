using System.Text.Json.Serialization;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Webhooks;

namespace Crawlstone.Engine.Jobs.Projections;

/// <summary>
/// How many pages of a job are in which state.
/// Every change but the deletion of expired pages is a <see cref="Running.JobChange"/> under the job's lock.
/// </summary>
public sealed record JobProgress
{
    /// <summary>
    /// The id of the job.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Whether the job runs, or how it ended.
    /// </summary>
    public JobStatus Status { get; init; }

    /// <summary>
    /// All pages of the job, whatever their state.
    /// </summary>
    public int Discovered { get; init; }

    /// <summary>
    /// The pages that wait for their turn within the job.
    /// </summary>
    public int Pending { get; init; }

    /// <summary>
    /// The pages that are on their way to a worker or being scraped.
    /// </summary>
    public int Dispatched { get; init; }

    /// <summary>
    /// The pages that were scraped.
    /// </summary>
    public int Completed { get; init; }

    /// <summary>
    /// The pages that failed.
    /// </summary>
    public int Failed { get; init; }

    /// <summary>
    /// The pages that were left out on purpose.
    /// </summary>
    public int Skipped { get; init; }

    /// <summary>
    /// The skipped pages nobody ever asked for, which take no room from the others.
    /// </summary>
    public int Unasked { get; init; }

    /// <summary>
    /// The completed pages that were read without the job's actions.
    /// </summary>
    public int WithoutActions { get; init; }

    /// <summary>
    /// The address the start of a crawl led to, <c>null</c> for a batch and until a fetch of the start got a page.
    /// </summary>
    public Uri? LandedAt { get; init; }

    /// <summary>
    /// Who refused the job more pages, <c>null</c> while it goes on. Those under way still come to their end.
    /// </summary>
    public string? RefusedBy { get; init; }

    /// <summary>
    /// The events the job's webhook wants, empty for a job without a webhook.
    /// </summary>
    public IReadOnlyList<WebhookEvent> WebhookEvents { get; init; } = [];

    /// <summary>
    /// Whether a cancel counts as completed for the webhook, as Firecrawl's clients expect.
    /// </summary>
    public bool TellsOfCancel { get; init; }

    /// <summary>
    /// How many events were recorded for the webhook, those given up included.
    /// </summary>
    public int WebhookCount { get; init; }

    /// <summary>
    /// When the last change of the job was saved.
    /// </summary>
    public required DateTimeOffset LastProgressAt { get; init; }

    /// <summary>
    /// When pages and results get deleted, <c>null</c> while the job runs and once they are deleted.
    /// </summary>
    public DateTimeOffset? PagesExpireAt { get; init; }

    /// <summary>
    /// The pages of the job without the skipped ones.
    /// </summary>
    [JsonIgnore]
    public int Total => Discovered - Skipped;

    /// <summary>
    /// The pages that count against the limit of a crawl.
    /// </summary>
    [JsonIgnore]
    public int Taken => Discovered - Unasked;

    /// <summary>
    /// Whether no page is pending or dispatched.
    /// </summary>
    [JsonIgnore]
    public bool IsDone => Pending == 0 && Dispatched == 0;

    /// <summary>
    /// The progress with one more page in this state.
    /// </summary>
    public JobProgress WithNew(JobPageState state) =>
        Counting(state, 1) with
        {
            Discovered = Discovered + 1
        };

    /// <summary>
    /// The progress with one page moved between these states.
    /// </summary>
    public JobProgress Moved(JobPageState from, JobPageState to) => Counting(from, -1).Counting(to, 1);

    /// <summary>
    /// The progress once the pending and dispatched pages were given up.
    /// </summary>
    public JobProgress WithoutOpenPages() =>
        this with
        {
            Pending = 0,
            Dispatched = 0
        };

    // The cancelled ones are what is missing from the total
    private JobProgress Counting(JobPageState state, int change) =>
        state switch
        {
            JobPageState.Pending => this with
            {
                Pending = Pending + change
            },

            JobPageState.Dispatched => this with
            {
                Dispatched = Dispatched + change
            },

            JobPageState.Completed => this with
            {
                Completed = Completed + change
            },

            JobPageState.Failed => this with
            {
                Failed = Failed + change
            },

            JobPageState.Skipped => this with
            {
                Skipped = Skipped + change
            },

            _ => this
        };
}
