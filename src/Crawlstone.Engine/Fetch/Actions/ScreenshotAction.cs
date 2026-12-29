using System.Text.Json.Serialization;
using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Fetch.Actions;

/// <summary>
/// Takes a picture of the page at this step.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScreenshotAction : PageAction
{
    /// <summary>
    /// Whether the picture shows the whole page, not only the window.
    /// </summary>
    public bool FullPage { get; init; }

    /// <summary>
    /// JPEG quality, or <c>null</c> for the default.
    /// </summary>
    public int? Quality { get; init; }

    /// <summary>
    /// File format of the picture; <c>null</c> gives a JPEG with a quality and a PNG without one.
    /// </summary>
    public ImageFormat? Format { get; init; }

    /// <summary>
    /// Window size for this picture, or <c>null</c> to keep the current one.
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
