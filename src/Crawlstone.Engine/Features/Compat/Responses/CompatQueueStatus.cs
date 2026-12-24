namespace Crawlstone.Engine.Features.Compat.Responses;

public sealed record CompatQueueStatus(
    int JobsInQueue,
    int ActiveJobsInQueue,
    int WaitingJobsInQueue,
    int MaxConcurrency
)
{
    public bool Success => true;
}
