namespace Flint.Features.Jobs;

/// <summary>The state and counters of a job.</summary>
public sealed record JobSummary(
    Guid Id,
    JobKind Kind,
    JobStatus Status,
    Uri? Url,
    int Total,
    int Completed,
    int Failed,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    DateTimeOffset? ExpiresAt,
    string? Error);
