using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scraping;

/// <summary>
/// Asks for the cleaned HTML of the page.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record HtmlFormat : FormatRequest;
