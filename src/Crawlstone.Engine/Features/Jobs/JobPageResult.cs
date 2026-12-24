using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>A page of a job as the native API shows it.</summary>
public sealed record JobPageResult
{
    public required Guid Id { get; init; }

    public required Uri Url { get; init; }

    public required JobPageState State { get; init; }

    public int? StatusCode { get; init; }

    public string? Title { get; init; }

    public FetchRung? Rung { get; init; }

    public long? DurationMs { get; init; }

    public DateTimeOffset? FetchedAt { get; init; }

    public string? Error { get; init; }

    public string? ErrorCode { get; init; }

    // Of a completed page, when it was asked for
    public ScrapeResult? Content { get; init; }
}
