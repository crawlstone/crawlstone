using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Scraping;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MarkdownFormat : FormatRequest;
