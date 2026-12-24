using System.Text.Json;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>An entry of a list that mixes `"pdf"` and `{ "type": "pdf" }`.</summary>
internal sealed record NamedOption(string Path, string Name, JsonElement Json)
{
    public static IReadOnlyList<NamedOption> ListOf(string field, IReadOnlyList<JsonElement>? sent) =>
        [.. (sent ?? []).Select((json, index) => Of($"{field}[{index}]", json))];

    public IEnumerable<string> Warnings => UnsupportedOptions.WarningsOf(Name, Json);

    private static NamedOption Of(string path, JsonElement json)
    {
        var name = json.ValueKind is JsonValueKind.Object && json.TryGetProperty("type", out var type)
            ? type
            : json;

        return name.ValueKind is JsonValueKind.String
            ? new NamedOption(path, name.GetString()!, json)
            : throw CompatRefusals.Of(path, $"`{path}` needs a `type`.");
    }
}
