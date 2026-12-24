namespace Crawlstone.Engine.Features.Jobs.Events;

/// <summary>Every page was done with, whatever became of it.</summary>
public sealed record JobCompleted(
    int Total,
    int Completed,
    int Failed,
    DateTimeOffset ExpiresAt,
    int WithoutActions = 0
);
