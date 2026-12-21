using System.Text.Json.Serialization;

namespace Flint.Features.Scraping;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MarkdownFormat : FormatRequest;
