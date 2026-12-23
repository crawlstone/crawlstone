using System.Text.Json;

namespace Crawlstone.Features.Extraction;

/// <summary>What a caller wants out of a page: a JSON Schema, words, or both, as `JsonQueryRules` allows.</summary>
public sealed record JsonQuery(JsonElement? Schema, string? Prompt);
