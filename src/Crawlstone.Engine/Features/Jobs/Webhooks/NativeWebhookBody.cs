namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// What a webhook receives. `Id` is the same for each try of a delivery. `Page` comes with `job.page` and without its
/// content, `Job` with the other events.
/// </summary>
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
