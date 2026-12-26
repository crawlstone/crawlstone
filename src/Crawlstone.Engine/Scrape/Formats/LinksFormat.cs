using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scrape.Formats;

/// <summary>
/// Asks for the links of the page.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LinksFormat : FormatRequest;
