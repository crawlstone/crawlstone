using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Jobs;

/// <summary>
/// What a host's <c>IScraper</c> throws for a page of a job that can't be scraped yet.
/// The page doesn't fail but is tried again later, as often as it takes. Throw it before anything is fetched.
/// </summary>
/// <param name="error">Why, for a caller that is no job.</param>
/// <param name="after">How long the page waits until then.</param>
public sealed class PagePostponedException(CrawlstoneError error, TimeSpan after) : CrawlstoneException(error)
{
    /// <summary>
    /// How long the page waits until it is tried again.
    /// </summary>
    public TimeSpan After { get; } = after;
}
