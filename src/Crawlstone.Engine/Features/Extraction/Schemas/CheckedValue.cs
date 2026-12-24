using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>A value of an answer and where it stands there.</summary>
internal readonly record struct CheckedValue(JsonElement Json, string Path)
{
    private const int MaxPathLength = 200;

    public CheckedValue Member(string name, JsonElement json) => new(json, Shorten($"{Path}.{name}"));

    public CheckedValue Item(int index, JsonElement json) => new(json, Shorten($"{Path}[{index}]"));

    public static string Shorten(string path) =>
        path.Length > MaxPathLength && !path.EndsWith('…')
            ? $"{path[..MaxPathLength]}…"
            : path;
}
