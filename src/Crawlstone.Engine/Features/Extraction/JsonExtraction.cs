using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction;

/// <summary>
/// What a language model read out of a page as JSON.
/// </summary>
/// <param name="Value">An answer that fits the schema, or any JSON object when there was none.</param>
/// <param name="Usage">Tokens of every call the answer took.</param>
/// <param name="Warnings">Sentences for the caller, such as that the end of a long page was left out.</param>
public sealed record JsonExtraction(
    JsonElement Value,
    ModelUsage Usage,
    IReadOnlyList<string> Warnings
);
