using Crawlstone.Engine.Features.Jobs.Crawling;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>What became of a page: its result, or why there is none.</summary>
public sealed record PageOutcome(ScrapeResult? Result, CrawlstoneError? Error, TimeSpan Duration)
{
    // Set for a page that is none of the crawl after all, which then has neither a result nor an error
    public PageOmission? Omission { get; init; }

    // Of a crawl only
    public CrawlFindings? Findings { get; init; }

    // Its cause is in the log
    public static PageOutcome Unexpected { get; } =
        new(null, new CrawlstoneError(ErrorCode.Internal, "Crawlstone failed on this page."), TimeSpan.Zero);

    public static PageOutcome EndsCrawlstone { get; } =
        new(
            null,
            new CrawlstoneError(
                ErrorCode.Internal, $"Crawlstone ended {PageStarts.Most} times while it worked on this page."),
            TimeSpan.Zero);

    public static PageOutcome MayHaveActed { get; } =
        new(
            null,
            new CrawlstoneError(
                ErrorCode.Internal,
                "Crawlstone ended while it worked on this page. Its actions may have run, so they are not run again."),
            TimeSpan.Zero);

    // Its actions may have run, and a form they sent must not be sent twice
    public bool IsLast { get; init; }

    // No action began and the page's mark is gone. One it has all the same is another instance's, which finishes it
    public bool IsReleased { get; init; }

    // The ladder has tried its rungs, but the site may be back once the rest of the job is done
    public bool IsWorthAnotherTry =>
        !IsLast && Error?.Code is (ErrorCode.ConnectionFailed or ErrorCode.Timeout);
}
