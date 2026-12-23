using System.Text.Json.Serialization;

namespace Crawlstone.Features.Scraping;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MarkdownFormat : FormatRequest;
