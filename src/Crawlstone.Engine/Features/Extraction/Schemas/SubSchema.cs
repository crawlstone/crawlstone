using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>A schema inside another; `IsSamePlace` when both judge the same value.</summary>
internal sealed record SubSchema(
    string Path,
    JsonElement Schema,
    bool IsSamePlace
);
