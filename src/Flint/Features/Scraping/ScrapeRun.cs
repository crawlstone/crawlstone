using Flint.Features.Activity;
using Flint.Features.Fetching;
using Flint.Infrastructure.Callers;

namespace Flint.Features.Scraping;

/// <summary>One scrape under way: what is asked for, by whom, and the entry that records it.</summary>
internal sealed record ScrapeRun(
    ScrapeRequest Request,
    Caller Caller,
    RequestEntry Entry
)
{
    public ActionProgress Progress { get; } = new();

    public TimeSpan Timeout => TimeSpan.FromMilliseconds(Request.Request.TimeoutMs);
}
