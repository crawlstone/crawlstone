using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Views;

/// <summary>
/// What starting a job again would do, or why it cannot.
/// </summary>
public sealed record RunAgainPlan
{
    /// <summary>
    /// Why the job cannot run again, <c>null</c> when it can.
    /// </summary>
    public string? Problem { get; init; }

    /// <summary>
    /// Whether the new job is a crawl or a batch.
    /// </summary>
    public JobKind Kind { get; init; }

    /// <summary>
    /// The start address of a crawl, <c>null</c> for a batch.
    /// </summary>
    public Uri? Url { get; init; }

    /// <summary>
    /// How many addresses a batch would scrape, 0 for a crawl.
    /// </summary>
    public int Addresses { get; init; }

    /// <summary>
    /// Whether the request sends headers of its own.
    /// </summary>
    public bool SendsHeaders { get; init; }

    /// <summary>
    /// Whether the request has actions.
    /// </summary>
    public bool RunsActions { get; init; }

    /// <summary>
    /// Whether the job reports to a webhook.
    /// </summary>
    public bool HasWebhook { get; init; }

    /// <summary>
    /// The plan of a job that cannot run again.
    /// </summary>
    public static RunAgainPlan Impossible(string problem) => new() { Problem = problem };
}
