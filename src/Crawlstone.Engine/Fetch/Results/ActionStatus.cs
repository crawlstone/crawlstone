namespace Crawlstone.Engine.Fetch.Results;

/// <summary>
/// Whether an action ran.
/// </summary>
public enum ActionStatus
{
    Applied,

    /// <summary>
    /// It was given up on the way, since the page left for another site.
    /// </summary>
    Failed,

    /// <summary>
    /// It never began.
    /// </summary>
    Skipped
}
