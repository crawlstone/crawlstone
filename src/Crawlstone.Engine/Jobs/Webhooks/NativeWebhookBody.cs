using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Webhooks;

/// <summary>
/// The body a webhook receives for a job of the native API.
/// </summary>
/// <param name="Id">Id of the delivery, the same for each try.</param>
/// <param name="Type">
/// The event: <c>job.started</c>, <c>job.page</c>, <c>job.completed</c> or <c>job.failed</c>.
/// </param>
/// <param name="JobId">The job the event is about.</param>
/// <param name="Kind">Whether the job is a crawl or a batch.</param>
/// <param name="Page">The page without its content, only for <c>job.page</c>.</param>
/// <param name="Job">The job's state and counts, only for the other events.</param>
/// <param name="Metadata">The metadata of the webhook as the caller sent it.</param>
/// <param name="CreatedAt">When the event happened.</param>
public sealed record NativeWebhookBody(
    Guid Id,
    string Type,
    Guid JobId,
    JobKind Kind,
    JobPageResult? Page,
    JobSummary? Job,
    IReadOnlyDictionary<string, string> Metadata,
    DateTimeOffset CreatedAt
);
