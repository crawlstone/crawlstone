using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scrape.Formats;

/// <summary>
/// Asks a language model for the passages of the page that fit a query.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record HighlightsFormat : FormatRequest
{
    /// <summary>
    /// What the passages are about.
    /// </summary>
    public string Query { get; init; } = "";

    /// <summary>
    /// The most characters of all passages together, from 100 to 20,000, <c>null</c> for no limit.
    /// </summary>
    public int? MaxCharacters { get; init; }
}
