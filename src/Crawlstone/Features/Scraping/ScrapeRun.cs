using Crawlstone.Features.Activity;
using Crawlstone.Features.Fetching;
using Crawlstone.Infrastructure.Callers;

namespace Crawlstone.Features.Scraping;

/// <summary>One scrape under way: what is asked for, by whom, and the entry that records it.</summary>
internal sealed record ScrapeRun(
    ScrapeRequest Request,
    Caller Caller,
    RequestEntry Entry,
    ActionProgress Progress,
    IScrapeSteps? Steps
)
{
    public bool IsOfJob => Caller.Kind is CallerKind.Job;

    public TimeSpan Timeout => TimeSpan.FromMilliseconds(Request.Request.TimeoutMs);
}
