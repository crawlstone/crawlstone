namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// The page to load. `Admit` is asked before each address the page itself goes to, and throws the `CrawlstoneException`
/// that keeps it from there. `Languages` is the header Accept-Language. `Patience` has run since the rung began, so the
/// wait for a place counts too.
/// </summary>
internal sealed record VisitPlan(
    FetchRequest Request,
    string Languages,
    Func<Uri, Task> Admit,
    PageLimits Limits,
    PagePatience Patience
);
