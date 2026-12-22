using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching.Ladder;

/// <summary>What one attempt brought: a page, or why there is none.</summary>
internal sealed record AttemptReport(
    LadderStep Step,
    FetchAttempt Attempt,
    FetchedPage? Page,
    FlintException? Failure);
