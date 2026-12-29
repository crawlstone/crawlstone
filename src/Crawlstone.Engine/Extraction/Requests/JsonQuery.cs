using System.Text.Json;

namespace Crawlstone.Engine.Extraction.Requests;

/// <summary>
/// What a caller wants out of a page: a JSON Schema, words, or both.
/// </summary>
/// <param name="Schema">JSON Schema the answer has to fit, <c>null</c> when any JSON object will do.</param>
/// <param name="Prompt">What the caller asks for in words, <c>null</c> when the schema says it all.</param>
public sealed record JsonQuery(JsonElement? Schema, string? Prompt)
{
    // What the model is to do, when that is not to read values out of a page
    internal string? Task { get; init; }
}
