using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>Values as JSON Schema tells them apart: `1` is `1.0`, and the order of properties means nothing.</summary>
internal static class JsonEquality
{
    public static IEqualityComparer<JsonElement> Comparer { get; } =
        EqualityComparer<JsonElement>.Create(JsonElement.DeepEquals, HashOf);

    private static int HashOf(JsonElement value) =>
        value.ValueKind switch
        {
            JsonValueKind.String => value.GetString()!.GetHashCode(),
            JsonValueKind.Number => value.GetDouble().GetHashCode(),
            JsonValueKind.Array => value.EnumerateArray().Aggregate(1, Joined),
            JsonValueKind.Object => value.EnumerateObject().Aggregate(2, (all, member) => all ^ HashOf(member)),
            _ => (int)value.ValueKind
        };

    private static int Joined(int hash, JsonElement item) => HashCode.Combine(hash, HashOf(item));

    private static int HashOf(JsonProperty member) => HashCode.Combine(member.Name, HashOf(member.Value));
}
