using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// One page of a job in the table.
/// </summary>
/// <param name="Id">Unique identifier of the page.</param>
/// <param name="Ordinal">The position in order of discovery, from 1.</param>
/// <param name="Url">The address of the page.</param>
/// <param name="State">Where the page stands.</param>
/// <param name="StatusCode">The HTTP status the site answered with, <c>null</c> without a result.</param>
/// <param name="Rung">The fetching step that brought the result, <c>null</c> without one.</param>
/// <param name="DurationMs">How long the last try took, in milliseconds.</param>
/// <param name="ErrorCode">The code of <paramref name="Error"/>.</param>
/// <param name="Error">Why the last try failed or the page was skipped, <c>null</c> otherwise.</param>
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
