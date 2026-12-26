namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// What a scroll distance is measured in.
/// </summary>
public enum ScrollUnit
{
    Pixels,
    /// <summary>
    /// The height or width of the window, or of the box that is scrolled.
    /// </summary>
    Viewport,
    /// <summary>
    /// All the way to the end.
    /// </summary>
    Max
}
