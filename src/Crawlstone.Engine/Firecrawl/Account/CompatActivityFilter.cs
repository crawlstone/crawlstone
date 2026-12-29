using Microsoft.AspNetCore.Mvc;

namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// Which requests of the last 24 hours to list.
/// </summary>
/// <param name="Endpoint">Lists requests of this endpoint only, as <c>batch_scrape</c>, <c>null</c> for all.</param>
/// <param name="Limit">How many requests one part holds, 1 to 100; <c>null</c> for 50.</param>
/// <param name="Cursor">The <c>cursor</c> of the part before, <c>null</c> for the first part.</param>
public sealed record CompatActivityFilter(
    [FromQuery(Name = "endpoint")] string? Endpoint = null,
    [FromQuery(Name = "limit")] int? Limit = null,
    [FromQuery(Name = "cursor")] string? Cursor = null
);
