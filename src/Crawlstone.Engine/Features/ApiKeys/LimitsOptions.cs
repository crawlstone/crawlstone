using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.ApiKeys;

[RuntimeSettings("Limits", Order = 100)]
public sealed class LimitsOptions
{
    [Setting("Requests", "How many requests a key without a limit of its own may send.", Unit = "per minute")]
    public int RequestsPerMinute { get; set; } = 300;

    [Setting("Status requests", "How often a key may ask how a job is doing, on top.", Unit = "per minute")]
    public int StatusRequestsPerMinute { get; set; } = 1_500;

    [Setting("Scrapes at once", "How many scrapes callers wait for run at the same time.")]
    public int ConcurrentScrapes { get; set; } = 16;

    [Setting("Waiting scrapes", "How many more wait for their turn before Crawlstone refuses one.")]
    public int QueuedScrapes { get; set; } = 200;
}
