using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// A fetch for which no way of fetching, such as plain HTTP or a browser, got a page.
/// </summary>
public sealed class FetchException(CrawlstoneException cause, IReadOnlyList<FetchAttempt> attempts)
    : CrawlstoneException(cause.Error, cause)
{
    /// <summary>
    /// Every attempt in order.
    /// </summary>
    public IReadOnlyList<FetchAttempt> Attempts { get; } = attempts;
}
