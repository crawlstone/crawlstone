using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scrape.Formats;

/// <summary>
/// Asks for the links of the page.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LinksFormat : FormatRequest
{
    /// <summary>
    /// Whether the links have their texts: <c>false</c> leaves them out, <c>true</c> gives an empty one to a link
    /// without a text, and <c>null</c> leaves out that one alone.
    /// </summary>
    public bool? IncludeText { get; init; }
}
