using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Features.Jobs.Requests;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Jobs;

[RuntimeSettings("Jobs", Order = 80)]
public sealed class JobsOptions
{
    public const int MostWorkers = 64;

    [Setting("Pages at once", "How many pages of all jobs together are scraped at the same time.")]
    [Range(1, MostWorkers)]
    public int Workers { get; set; } = 8;

    [Setting("Pages per job", "How many pages of one job are under way at once when its request doesn't say.")]
    [Range(1, MostWorkers)]
    public int DefaultConcurrency { get; set; } = 5;

    [Setting("Most pages per job", "What a request may ask for; more counts as this many."), Range(1, MostWorkers)]
    public int MaxConcurrency { get; set; } = 20;

    [Setting("Pages of a crawl", "The most pages a crawl may have; a request for more gets this many.")]
    [Range(1, CrawlRules.MaxPages)]
    public int MaxPagesPerCrawl { get; set; } = CrawlRules.MaxPages;

    [Setting("Results", "How long the pages of a job are kept after its end.", Unit = "hours"), Range(1, 8_760)]
    public int RetentionHours { get; set; } = 24;

    /// <summary>How many pages of a job are under way at once, so no job keeps the others waiting.</summary>
    public int WindowOf(int? requested) => Math.Min(requested ?? DefaultConcurrency, MaxConcurrency);
}
