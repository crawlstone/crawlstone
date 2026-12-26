using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scraping;

/// <summary>
/// Asks for the links of the page.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LinksFormat : FormatRequest;
