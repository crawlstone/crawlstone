using Flint.Features.Jobs.Crawling;
using Flint.Features.Scraping;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Jobs.Running;

/// <summary>What became of a page: its result, or why there is none.</summary>
public sealed record PageOutcome(ScrapeResult? Result, FlintError? Error, TimeSpan Duration)
{
    // Set for a page that is none of the crawl after all, which then has neither a result nor an error
    public PageOmission? Omission { get; init; }

    // Of a crawl only
    public CrawlFindings? Findings { get; init; }

    // Its cause is in the log
    public static PageOutcome Unexpected { get; } =
        new(null, new FlintError(ErrorCode.Internal, "Flint failed on this page."), TimeSpan.Zero);

    public static PageOutcome EndsFlint { get; } =
        new(
            null,
            new FlintError(ErrorCode.Internal, $"Flint ended {PageStarts.Most} times while it worked on this page."),
            TimeSpan.Zero);

    // The ladder has tried its rungs, but the site may be back once the rest of the job is done
    public bool IsWorthAnotherTry => Error?.Code is ErrorCode.ConnectionFailed or ErrorCode.Timeout;
}
