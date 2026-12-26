using Crawlstone.Engine.Jobs.ValueObjects;
using Microsoft.AspNetCore.Mvc;

namespace Crawlstone.Engine.Jobs.Requests;

/// <summary>
/// Which jobs to list, the newest first.
/// </summary>
/// <param name="Kind">Lists jobs of this kind only, <c>null</c> for both.</param>
/// <param name="Status">Lists jobs with this status only, <c>null</c> for all.</param>
/// <param name="After">The <c>next</c> of the part before, <c>null</c> for the first part.</param>
/// <param name="Limit">How many jobs one part holds, 1 to 200; <c>null</c> for 50.</param>
public sealed record JobFilter(
    [FromQuery(Name = "kind")] JobKind? Kind = null,
    [FromQuery(Name = "status")] JobStatus? Status = null,
    [FromQuery(Name = "after")] string? After = null,
    [FromQuery(Name = "limit")] int? Limit = null
);
