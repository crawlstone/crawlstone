using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

// A schema inside another; `IsSamePlace` when both judge the same value
internal sealed record SubSchema(
    string Path,
    JsonElement Schema,
    bool IsSamePlace
);
