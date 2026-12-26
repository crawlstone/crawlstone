using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scraping;

/// <summary>
/// Asks for the page as markdown.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MarkdownFormat : FormatRequest;
