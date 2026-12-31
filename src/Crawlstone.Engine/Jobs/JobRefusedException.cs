using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Jobs;

/// <summary>
/// What a host's <c>IScraper</c> throws for a page of a job that may not go on.
/// The page fails and no further one starts. The job is cancelled once those under way have ended, so it never looks
/// complete.
/// </summary>
/// <param name="error">Why the page fails.</param>
/// <param name="by">Who cancels the job, as its history names it.</param>
public sealed class JobRefusedException(CrawlstoneError error, string by) : CrawlstoneException(error)
{
    /// <summary>
    /// Who cancels the job, as its history names it.
    /// </summary>
    public string By { get; } = by;
}
