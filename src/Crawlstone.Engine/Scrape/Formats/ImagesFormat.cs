using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scrape.Formats;

/// <summary>
/// Asks for the images of the page.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ImagesFormat : FormatRequest
{
    /// <summary>
    /// Whether the images have their alt texts: <c>false</c> leaves them out, <c>true</c> gives an empty one to an
    /// image without an alt text, and <c>null</c> leaves out that one alone.
    /// </summary>
    public bool? IncludeAlt { get; init; }
}
