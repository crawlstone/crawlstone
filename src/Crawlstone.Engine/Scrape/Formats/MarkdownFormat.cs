using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scrape.Formats;

/// <summary>
/// Asks for the page as markdown.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MarkdownFormat : FormatRequest
{
    /// <summary>
    /// Whether links stay links, or become their text.
    /// </summary>
    public bool IncludeLinks { get; init; } = true;

    /// <summary>
    /// Whether images are written, or left out.
    /// </summary>
    public bool IncludeImages { get; init; } = true;
}
