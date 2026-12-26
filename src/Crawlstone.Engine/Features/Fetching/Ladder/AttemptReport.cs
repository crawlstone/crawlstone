using Crawlstone.Engine.Common.Errors;

namespace Crawlstone.Engine.Features.Fetching.Ladder;

// What one attempt brought: a page, or why there is none
internal sealed record AttemptReport(
    LadderStep Step,
    FetchAttempt Attempt,
    FetchedPage? Page,
    CrawlstoneException? Failure);
