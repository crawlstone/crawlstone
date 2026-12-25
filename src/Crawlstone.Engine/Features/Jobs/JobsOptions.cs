using Crawlstone.Engine.Features.Jobs.Requests;

namespace Crawlstone.Engine.Features.Jobs;

public sealed class JobsOptions
{
    public const string Section = "Crawlstone:Jobs";

    public const int MostWorkers = 64;

    // How many pages of all jobs together are scraped at the same time
    public int Workers { get; set; } = 8;

    // How many pages of one job are under way at once when its request doesn't say
    public int DefaultConcurrency { get; set; } = 5;

    // What a request may ask for; more counts as this many
    public int MaxConcurrency { get; set; } = 20;

    // The most pages a crawl may have; a request for more gets this many
    public int MaxPagesPerCrawl { get; set; } = CrawlRules.MaxPages;

    // How long the pages of a job are kept after its end, in hours
    public int RetentionHours { get; set; } = 24;

    /// <summary>How many pages of a job are under way at once, so no job keeps the others waiting.</summary>
    public int WindowOf(int? requested) => Math.Min(requested ?? DefaultConcurrency, MaxConcurrency);
}
