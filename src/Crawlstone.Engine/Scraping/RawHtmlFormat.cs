using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scraping;

/// <summary>
/// Asks for the whole HTML of the page, not cleaned.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RawHtmlFormat : FormatRequest;
