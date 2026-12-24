using Microsoft.AspNetCore.Mvc;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// Which pages of a job to list: the completed ones in the order they were completed, any others in order of discovery.
/// `After` is the `Next` of the part before under the same `State`; a part with content ends early when it gets too
/// large.
/// </summary>
public sealed record JobPageFilter(
    [FromQuery(Name = "state")] JobPageState? State = null,
    [FromQuery(Name = "after")] string? After = null,
    [FromQuery(Name = "limit")] int? Limit = null,
    [FromQuery(Name = "include")] JobPageExtra? Include = null
);
