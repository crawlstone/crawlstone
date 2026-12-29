using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Firecrawl.Scrape;

/// <summary>
/// An image with its alt text.
/// </summary>
/// <param name="Url">The address of the image.</param>
/// <param name="Alt">The alt text, <c>null</c> when there is none.</param>
public sealed record CompatImage(
    string Url,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Alt
);
