using Crawlstone.Infrastructure.Errors;

namespace Crawlstone.Features.Fetching.Ladder;

/// <summary>What one attempt brought: a page, or why there is none.</summary>
internal sealed record AttemptReport(
    LadderStep Step,
    FetchAttempt Attempt,
    FetchedPage? Page,
    CrawlstoneException? Failure);
