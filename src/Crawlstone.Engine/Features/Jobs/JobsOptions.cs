using Crawlstone.Engine.Features.Jobs.Requests;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// The limits of crawls and batches.
/// </summary>
public sealed class JobsOptions
{
    public const string Section = "Crawlstone:Jobs";

    /// <summary>
    /// The highest value the workers and both concurrency limits can be set to.
    /// </summary>
    public const int MostWorkers = 64;

    /// <summary>
    /// How many pages of all jobs together are scraped at the same time.
    /// </summary>
    public int Workers { get; set; } = 8;

    /// <summary>
    /// How many pages of one job run at once when its request does not say.
    /// </summary>
    public int DefaultConcurrency { get; set; } = 5;

    /// <summary>
    /// The most pages of one job that run at once; a request for more counts as this many.
    /// </summary>
    public int MaxConcurrency { get; set; } = 20;

    /// <summary>
    /// The most pages a crawl may have; a request for more gets this many.
    /// </summary>
    public int MaxPagesPerCrawl { get; set; } = CrawlRules.MaxPages;

    /// <summary>
    /// How many hours the pages of a job are kept after it ended.
    /// </summary>
    public int RetentionHours { get; set; } = 24;

    /// <summary>
    /// How many pages of a job run at once when its request asks for <c>requested</c>.
    /// </summary>
    public int WindowOf(int? requested) => Math.Min(requested ?? DefaultConcurrency, MaxConcurrency);
}
