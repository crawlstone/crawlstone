namespace Crawlstone.Engine.Features.Jobs.Events;

public sealed record JobCancelled(
    string By,
    int Total,
    int Completed,
    int Failed,
    DateTimeOffset ExpiresAt,
    int WithoutActions = 0
);
