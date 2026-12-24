using Microsoft.AspNetCore.Mvc;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// Which jobs to list, the newest first; what is null doesn't narrow them. `After` is the `Next` of the part before.
/// </summary>
public sealed record JobFilter(
    [FromQuery(Name = "kind")] JobKind? Kind = null,
    [FromQuery(Name = "status")] JobStatus? Status = null,
    [FromQuery(Name = "after")] string? After = null,
    [FromQuery(Name = "limit")] int? Limit = null
);
