using System.Text.Json;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>A crawl or batch, written from its events. What its pages do meanwhile is in `JobProgress`.</summary>
public sealed record Job
{
    public required Guid Id { get; init; }

    public required JobKind Kind { get; init; }

    public JobStatus Status { get; init; }

    // Where a crawl starts; a batch has none
    public Uri? Url { get; init; }

    // The site of a crawl, or of the first page of a batch
    public string? Host { get; init; }

    // Without its secrets, to show
    public required JsonElement Request { get; init; }

    // To run, see `JobRequests`
    public required string ProtectedRequest { get; init; }

    public Guid? KeyId { get; init; }

    public JobFacade Facade { get; init; }

    // The key's name as it was then, or the member's
    public string? StartedBy { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset? FinishedAt { get; init; }

    // From then on the pages are gone, the job stays
    public DateTimeOffset? ExpiresAt { get; init; }

    public string? Error { get; init; }

    // Of a job that has ended; until then `JobProgress` counts
    public int Total { get; init; }

    public int Completed { get; init; }

    public int Failed { get; init; }

    public int WithoutActions { get; init; }
}
