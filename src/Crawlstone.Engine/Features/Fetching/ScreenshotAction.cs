using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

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
    /// JPEG quality; <c>null</c> gives a PNG.
    /// </summary>
    public int? Quality { get; init; }

    /// <summary>
    /// Window size for this picture, or <c>null</c> to keep the current one.
    /// </summary>
    public Viewport? Viewport { get; init; }
}
