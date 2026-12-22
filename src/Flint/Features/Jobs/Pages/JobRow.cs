namespace Flint.Features.Jobs.Pages;

/// <summary>
/// One job as the list shows it. `Done` counts the pages that came to an end, failed ones included. `Warning` holds all
/// of its warnings.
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
