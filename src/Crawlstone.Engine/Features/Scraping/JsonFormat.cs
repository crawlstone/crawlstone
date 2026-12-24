using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Scraping;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record JsonFormat : FormatRequest
{
    public JsonElement? Schema { get; init; }

    public string? Prompt { get; init; }
}
