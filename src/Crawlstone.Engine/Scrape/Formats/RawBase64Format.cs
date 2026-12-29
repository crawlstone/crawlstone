using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scrape.Formats;

/// <summary>
/// Asks for the bytes of the page as they came, whatever they are.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RawBase64Format : FormatRequest;
