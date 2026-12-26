using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scrape;

/// <summary>
/// Asks for the page as markdown.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MarkdownFormat : FormatRequest;
