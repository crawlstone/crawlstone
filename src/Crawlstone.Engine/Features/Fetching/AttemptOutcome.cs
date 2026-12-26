namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// What one try to get a page brought.
/// </summary>
public enum AttemptOutcome
{
    /// <summary>
    /// A page that was judged fine.
    /// </summary>
    Ok,
    /// <summary>
    /// The site refused.
    /// </summary>
    Blocked,
    /// <summary>
    /// A page without content, or one that still waits for its script.
    /// </summary>
    Empty,
    /// <summary>
    /// No page at all.
    /// </summary>
    Failed
}
