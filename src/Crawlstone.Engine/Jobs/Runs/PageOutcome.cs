using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Crawls;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Jobs.Runs;

/// <summary>
/// What became of a page: its result, or why there is none.
/// </summary>
/// <param name="Result">What was scraped, <c>null</c> when there is none; a duplicate left out keeps it.</param>
/// <param name="Error">Why the page failed, <c>null</c> when it was scraped or is left out.</param>
/// <param name="Duration">How long the scrape took.</param>
public sealed record PageOutcome(ScrapeResult? Result, CrawlstoneError? Error, TimeSpan Duration)
{
    /// <summary>
    /// Why the page is left out of its crawl, <c>null</c> when it is part of it.
    /// </summary>
    public PageOmission? Omission { get; init; }

    /// <summary>
    /// What the page brought its crawl, <c>null</c> for a batch and for a page that ended without being explored.
    /// </summary>
    public CrawlFindings? Findings { get; init; }

    /// <summary>
    /// The outcome of a page Crawlstone failed on; the cause is in the log.
    /// </summary>
    public static PageOutcome Unexpected { get; } =
        new(null, new CrawlstoneError(ErrorCode.Internal, "Crawlstone failed on this page."), TimeSpan.Zero);

    /// <summary>
    /// The outcome of a page Crawlstone repeatedly ended on.
    /// </summary>
    public static PageOutcome EndsCrawlstone { get; } =
        new(
            null,
            new CrawlstoneError(
                ErrorCode.Internal, $"Crawlstone ended {PageStarts.Most} times while it worked on this page."),
            TimeSpan.Zero);

    /// <summary>
    /// The outcome of a page whose actions may have run before Crawlstone ended.
    /// </summary>
    public static PageOutcome MayHaveActed { get; } =
        new(
            null,
            new CrawlstoneError(
                ErrorCode.Internal,
                "Crawlstone ended while it worked on this page. Its actions may have run, so they are not run again."),
            TimeSpan.Zero);

    /// <summary>
    /// Whether the page must not be tried again, since its actions may have run.
    /// </summary>
    public bool IsLast { get; init; }

    /// <summary>
    /// Who refuses the job more pages, <c>null</c> when it goes on.
    /// </summary>
    public string? EndsJobBy { get; init; }

    /// <summary>
    /// Whether no action began and the mark was removed; a mark found anyway is another instance's.
    /// </summary>
    public bool IsReleased { get; init; }

    /// <summary>
    /// Whether the error may be gone later, so that the page is tried again within the job.
    /// </summary>
    public bool IsWorthAnotherTry =>
        !IsLast && EndsJobBy is null && Error?.Code is (ErrorCode.ConnectionFailed or ErrorCode.Timeout);
}
