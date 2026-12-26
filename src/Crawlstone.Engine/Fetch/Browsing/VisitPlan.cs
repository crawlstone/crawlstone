using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Fetch.Browsing;

// Admit runs before each address and throws to forbid it; Patience has run since the rung began, place wait included
internal sealed record VisitPlan(
    FetchRequest Request,
    // The Accept-Language header
    string Languages,
    Func<Uri, Task> Admit,
    PageLimits Limits,
    PagePatience Patience
);
