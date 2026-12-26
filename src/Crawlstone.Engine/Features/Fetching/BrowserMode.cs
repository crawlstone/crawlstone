namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// When a page is loaded in a browser.
/// </summary>
public enum BrowserMode
{
    /// <summary>
    /// Only when the request or the page needs it.
    /// </summary>
    Auto,
    /// <summary>
    /// Every time.
    /// </summary>
    Always,
    /// <summary>
    /// Not at all, so waits, actions and screenshots are refused.
    /// </summary>
    Never
}
