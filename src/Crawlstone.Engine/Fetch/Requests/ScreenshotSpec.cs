namespace Crawlstone.Engine.Fetch.Requests;

/// <summary>
/// The picture to take of a page.
/// </summary>
/// <param name="FullPage">Whether it shows the whole page, not only the window.</param>
/// <param name="Quality">Quality of a JPEG or WebP, or <c>null</c> for the default.</param>
/// <param name="Format">File format of the image.</param>
/// <param name="Viewport">Window size, or <c>null</c> for the default.</param>
public sealed record ScreenshotSpec(
    bool FullPage,
    int? Quality,
    ImageFormat Format,
    Viewport? Viewport)
{
    /// <summary>
    /// CSS selector of the one element to show, or <c>null</c>.
    /// </summary>
    public string? Selector { get; init; }

    /// <summary>
    /// The part of the page to show, or <c>null</c>.
    /// </summary>
    public ImageClip? Clip { get; init; }
}
