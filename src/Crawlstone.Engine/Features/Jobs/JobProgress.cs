using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>How many pages of a job are where. Only a `JobChange` writes it, under the job's lock.</summary>
public sealed record JobProgress
{
    // The job's
    public required Guid Id { get; init; }

    public JobStatus Status { get; init; }

    // Every page there is, whatever its state
    public int Discovered { get; init; }

    public int Pending { get; init; }

    public int Dispatched { get; init; }

    public int Completed { get; init; }

    public int Failed { get; init; }

    public int Skipped { get; init; }

    // Of the completed ones, those the actions of the job were not meant for
    public int WithoutActions { get; init; }

    // Where the start of a crawl led to, once it was fetched
    public Uri? LandedAt { get; init; }

    // What its webhook wants to hear of; none without one
    public IReadOnlyList<WebhookEvent> WebhookEvents { get; init; } = [];

    // Firecrawl tells a webhook of every end, a cancelled one too
    public bool TellsOfCancel { get; init; }

    // How many events its webhook has got or will get
    public int WebhookCount { get; init; }

    public required DateTimeOffset LastProgressAt { get; init; }

    // Until the pages and their results are deleted, null while the job runs and once they are
    public DateTimeOffset? PagesExpireAt { get; init; }

    [JsonIgnore]
    public int Total => Discovered - Skipped;

    [JsonIgnore]
    public bool IsDone => Pending == 0 && Dispatched == 0;

    public JobProgress WithNew(JobPageState state) =>
        Counting(state, 1) with
        {
            Discovered = Discovered + 1
        };

    public JobProgress Moved(JobPageState from, JobPageState to) => Counting(from, -1).Counting(to, 1);

    /// <summary>After the open pages were given up.</summary>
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
