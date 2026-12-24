namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>How a job is doing, flat as Firecrawl has it, with a part of its documents.</summary>
public sealed record CompatJobStatus
{
    public bool Success => true;

    public required Guid Id { get; init; }

    // `scraping`, `completed`, `failed` or `cancelled`: a client asks again until it reads one of the last three
    public required string Status { get; init; }

    // Without the pages that failed, so it equals `Completed` at the end
    public required int Total { get; init; }

    public required int Completed { get; init; }

    public required int CreditsUsed { get; init; }

    public required DateTime CreatedAt { get; init; }

    public DateTime? CompletedAt { get; init; }

    // While the job runs, the earliest it can be
    public required DateTime ExpiresAt { get; init; }

    // Why a job failed
    public string? Error { get; init; }

    // As Firecrawl's other answers have it; its docs know none of a job
    public string? Warning { get; init; }

    // Only when there is a further document now, also while the job runs: the SDK follows it until there is none
    public string? Next { get; init; }

    // In the order the pages were completed, so `skip` with the number a client has brings what came since
    public required IReadOnlyList<CompatDocument> Data { get; init; }
}
