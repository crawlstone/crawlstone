using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scrape;

/// <summary>
/// Asks for the images of the page.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ImagesFormat : FormatRequest;
