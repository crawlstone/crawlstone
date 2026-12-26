using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>
/// Asks for the whole HTML of the page, not cleaned.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RawHtmlFormat : FormatRequest;
