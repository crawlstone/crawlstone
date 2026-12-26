using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// Prints the page to a PDF.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PdfAction : PageAction
{
    /// <summary>
    /// Name of the paper size, such as <c>A4</c>; <c>null</c> means <c>Letter</c>.
    /// </summary>
    public string? Format { get; init; }

    /// <summary>
    /// Whether the paper lies on its side.
    /// </summary>
    public bool Landscape { get; init; }

    /// <summary>
    /// Zoom of the print, from 0.1 to 2.
    /// </summary>
    public double Scale { get; init; } = 1;
}
