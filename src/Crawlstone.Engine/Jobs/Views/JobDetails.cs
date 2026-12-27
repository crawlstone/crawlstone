using System.Text.Json;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Views;

/// <summary>
/// A job as its page shows it: what was asked, how far it is and how it ended.
/// </summary>
public sealed record JobDetails
{
    /// <summary>
    /// Unique identifier of the job.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Whether the job is a crawl or a batch.
    /// </summary>
    public required JobKind Kind { get; init; }

    /// <summary>
    /// Whether the job runs, or how it ended.
    /// </summary>
    public required JobStatus Status { get; init; }

    /// <summary>
    /// The address a crawl starts at, <c>null</c> for a batch.
    /// </summary>
    public Uri? Url { get; init; }

    /// <summary>
    /// The host of the crawl's start or of the batch's first address, <c>null</c> without one.
    /// </summary>
    public string? Host { get; init; }

    /// <summary>
    /// The request as it may be shown, without its secrets.
    /// </summary>
    public required JsonElement Request { get; init; }

    /// <summary>
    /// The name of the key or dashboard member who started the job.
    /// </summary>
    public string? StartedBy { get; init; }

    /// <summary>
    /// The API key that started the job, <c>null</c> when none did.
    /// </summary>
    public Guid? KeyId { get; init; }

    /// <summary>
    /// Whether an API key started the job.
    /// </summary>
    public bool StartedWithKey => KeyId is not null;

    /// <summary>
    /// When the job was started.
    /// </summary>
    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>
    /// When the job ended, <c>null</c> while it runs.
    /// </summary>
    public DateTimeOffset? FinishedAt { get; init; }

    /// <summary>
    /// From when on the pages and their results are deleted, <c>null</c> while the job runs.
    /// </summary>
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>
    /// Whether the pages and their results have expired.
    /// </summary>
    public bool IsExpired { get; init; }

    /// <summary>
    /// Why the job failed, <c>null</c> for any other job.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// Who cancelled the job, <c>null</c> unless it was cancelled.
    /// </summary>
    public string? CancelledBy { get; init; }

    /// <summary>
    /// The pages of the job without the skipped ones.
    /// </summary>
    public int Total { get; init; }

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
    /// What the starter should know about the pages, a sentence each.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>
    /// Whether the job reports to a webhook.
    /// </summary>
    public bool HasWebhook { get; init; }

    /// <summary>
    /// Whether the webhook is told of a cancel, as Firecrawl's clients expect.
    /// </summary>
    public bool TellsWebhookOfCancel { get; init; }

    /// <summary>
    /// How long results stay readable after a job ends, as currently configured.
    /// </summary>
    public TimeSpan KeptFor { get; init; }

    /// <summary>
    /// Whether the job still runs.
    /// </summary>
    public bool IsRunning => Status is JobStatus.Running;

    /// <summary>
    /// The pages that are neither scraped nor failed.
    /// </summary>
    public int ToGo => Math.Max(Total - Completed - Failed, 0);
}
