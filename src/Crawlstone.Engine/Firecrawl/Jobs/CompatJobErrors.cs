namespace Crawlstone.Engine.Firecrawl.Jobs;

/// <summary>
/// The pages of a job that could not be fetched.
/// </summary>
/// <param name="Errors">The failed pages, except those robots.txt closes, and the homepages of other sites a crawl left out.</param>
/// <param name="RobotsBlocked">The addresses of the pages that robots.txt closes.</param>
public sealed record CompatJobErrors(IReadOnlyList<CompatPageError> Errors, IReadOnlyList<string> RobotsBlocked)
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;
}
