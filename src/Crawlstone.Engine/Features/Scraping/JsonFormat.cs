using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>
/// Asks for data that a language model reads from the page.
/// It needs a schema, a prompt or both.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record JsonFormat : FormatRequest
{
    /// <summary>
    /// The JSON Schema the data follows, <c>null</c> for none.
    /// </summary>
    public JsonElement? Schema { get; init; }

    /// <summary>
    /// What to read from the page, in words, <c>null</c> for none.
    /// </summary>
    public string? Prompt { get; init; }
}
