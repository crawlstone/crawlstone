using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction;

/// <summary>An answer that fits the schema, or any JSON object when there was none.</summary>
public sealed record JsonExtraction(
    JsonElement Value,
    ModelUsage Usage,
    IReadOnlyList<string> Warnings
);
