namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// One job as the list shows it. `Done` counts the pages that came to an end, failed ones included. `Warning` says
/// the one it has, or how many.
/// </summary>
public sealed record JobRow(
    Guid Id,
    JobKind Kind,
    JobStatus Status,
    Uri? Url,
    string? Host,
    int Total,
    int Done,
    int Failed,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    DateTimeOffset? ExpiresAt,
    string? StartedBy,
    string? Warning = null);
