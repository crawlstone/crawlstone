using System.Text.Json.Serialization;
using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Scrape.Formats;

/// <summary>
/// Asks for a picture of the page.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScreenshotFormat : FormatRequest
{
    /// <summary>
    /// Whether the whole page is pictured, not only the viewport.
    /// </summary>
    public bool FullPage { get; init; }

    /// <summary>
    /// The quality of a JPEG or WebP from 1 to 100, <c>null</c> for the default.
    /// A PNG takes none.
    /// </summary>
    public int? Quality { get; init; }

    /// <summary>
    /// The file format of the picture.
    /// </summary>
    public ImageFormat Format { get; init; }

    /// <summary>
    /// The size of the browser window in pixels, <c>null</c> for the default.
    /// </summary>
    public Viewport? Viewport { get; init; }

    /// <summary>
    /// CSS selector of an element to picture alone, the first visible one, <c>null</c> for none.
    /// </summary>
    public string? Selector { get; init; }

    /// <summary>
    /// The part of the page to picture, <c>null</c> for none.
    /// </summary>
    public ImageClip? Clip { get; init; }
}
