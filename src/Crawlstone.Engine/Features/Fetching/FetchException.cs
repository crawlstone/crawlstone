using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>A fetch no rung got a page for, with every attempt in order.</summary>
public sealed class FetchException(CrawlstoneException cause, IReadOnlyList<FetchAttempt> attempts)
    : CrawlstoneException(cause.Error, cause)
{
    public IReadOnlyList<FetchAttempt> Attempts { get; } = attempts;
}
