namespace Crawlstone.Engine.Features.Jobs;

/// <summary>The state and counters of a job, and what its caller should know about its pages, if anything.</summary>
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
    string? Error,
    IReadOnlyList<string> Warnings);
