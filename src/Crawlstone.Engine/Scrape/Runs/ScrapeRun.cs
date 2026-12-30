using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Scrape.Runs;

// One scrape under way: what is asked for, by whom, and the entry that records it
internal sealed record ScrapeRun(
    ScrapeRequest Request,
    Caller Caller,
    RequestEntry Entry,
    ActionProgress Progress,
    IScrapeSteps? Steps
)
{
    /// <summary>
    /// The formats the caller's model writes.
    /// </summary>
    public required ModelFormats Models { get; init; }

    public bool IsOfJob => Caller.Kind is CallerKind.Job;

    public TimeSpan Timeout => TimeSpan.FromMilliseconds(Request.Request.TimeoutMs);
}
