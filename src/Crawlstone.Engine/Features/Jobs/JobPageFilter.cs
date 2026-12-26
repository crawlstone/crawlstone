using Microsoft.AspNetCore.Mvc;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// Which pages of a job to list.
/// </summary>
/// <param name="State">Lists pages in this state only; completed ones come in the order they were completed.</param>
/// <param name="After">
/// The <c>next</c> of the part before under the same <c>state</c>, <c>null</c> for the first part.
/// </param>
/// <param name="Limit">How many pages one part holds, 1 to 200; <c>null</c> for 50.</param>
/// <param name="Include">
/// What each page holds beside its state; a part with content ends early when it gets too large.
/// </param>
public sealed record JobPageFilter(
    [FromQuery(Name = "state")] JobPageState? State = null,
    [FromQuery(Name = "after")] string? After = null,
    [FromQuery(Name = "limit")] int? Limit = null,
    [FromQuery(Name = "include")] JobPageExtra? Include = null
);
