namespace Crawlstone.Engine.Features.ApiKeys;

public sealed class LimitsOptions
{
    public const string Section = "Crawlstone:Limits";

    // How many requests a key without a limit of its own may send per minute
    public int RequestsPerMinute { get; set; } = 300;

    // How often per minute a key may ask how a job is doing, on top
    public int StatusRequestsPerMinute { get; set; } = 1_500;

    // How many scrapes callers wait for run at the same time
    public int ConcurrentScrapes { get; set; } = 16;

    // How many more wait for their turn before Crawlstone refuses one
    public int QueuedScrapes { get; set; } = 200;
}
