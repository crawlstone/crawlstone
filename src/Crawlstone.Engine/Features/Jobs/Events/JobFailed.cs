namespace Crawlstone.Engine.Features.Jobs.Events;

/// <summary>There was nothing to work on: a page that fails doesn't fail its job.</summary>
public sealed record JobFailed(
    string Reason,
    int Total,
    int Completed,
    int Failed,
    DateTimeOffset ExpiresAt,
    int WithoutActions = 0
);
