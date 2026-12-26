namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// The picture to take of a page.
/// </summary>
/// <param name="FullPage">Whether it shows the whole page, not only the window.</param>
/// <param name="Quality">JPEG quality, or <c>null</c> for the default.</param>
/// <param name="Format">File format of the image.</param>
/// <param name="Viewport">Window size, or <c>null</c> for the default.</param>
public sealed record ScreenshotSpec(
    bool FullPage,
    int? Quality,
    ImageFormat Format,
    Viewport? Viewport);
