using System.Text.Json.Serialization;
using Crawlstone.Engine.Content.Options;

namespace Crawlstone.Engine.Scrape.Formats;

/// <summary>
/// Asks for attributes of the elements that match CSS selectors, on the whole page.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AttributesFormat : FormatRequest
{
    /// <summary>
    /// The elements and the attribute to read of each.
    /// </summary>
    public IReadOnlyList<AttributeSelector> Selectors { get; init; } = [];
}
