using Crawlstone.Features.Fetching;

namespace Crawlstone.Features.Jobs.Views;

/// <summary>One address of a job in the table.</summary>
public sealed record JobPageRow(
    Guid Id,
    int Ordinal,
    Uri Url,
    JobPageState State,
    int? StatusCode,
    FetchRung? Rung,
    long? DurationMs,
    string? ErrorCode,
    string? Error
);
