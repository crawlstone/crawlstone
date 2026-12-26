using Crawlstone.Engine.Common.Errors;
using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Fetch.Ladder;

// What one attempt brought: a page, or why there is none
internal sealed record AttemptReport(
    LadderStep Step,
    FetchAttempt Attempt,
    FetchedPage? Page,
    CrawlstoneException? Failure);
