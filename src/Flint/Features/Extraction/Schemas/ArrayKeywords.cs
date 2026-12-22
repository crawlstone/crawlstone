using System.Text.Json;

namespace Flint.Features.Extraction.Schemas;

/// <summary>The keywords about the items of an array.</summary>
internal static class ArrayKeywords
{
    public static bool Fit(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        var count = value.Json.GetArrayLength();

        return Counts.Fit(check, schema, value, new CountKeywords("minItems", "maxItems", count, "items"))
            & FitsItems(check, schema, value)
            & HasContained(check, schema, value)
            & IsUnique(check, schema, value);
    }

    private static bool FitsItems(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        var (first, others) = PartsOf(schema);
        var fits = true;

        foreach (var (index, item) in value.Json.EnumerateArray().Index())
        {
            check.Work();
            var own = index < first.Count ? first[index] : others;
            if (own is { } judge) fits &= check.Judge(judge, value.Item(index, item));
        }

        return fits;
    }

    // The schemas of the first items, one each, and that of all others. Older schemas list the first in `items`
    private static (IReadOnlyList<JsonElement> First, JsonElement? Others) PartsOf(JsonElement schema)
    {
        var items = Find(schema, "items");
        if (items is { ValueKind: JsonValueKind.Array } listed)
            return ([.. listed.EnumerateArray()], Find(schema, "additionalItems"));

        return Find(schema, "prefixItems") is { } prefix
            ? ([.. prefix.EnumerateArray()], items)
            : ([], items);
    }

    private static JsonElement? Find(JsonElement schema, string keyword) =>
        schema.TryGetProperty(keyword, out var value)
            ? value
            : null;

    private static bool HasContained(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        if (Find(schema, "contains") is not { } wanted) return true;

        var count = value.Json
            .EnumerateArray()
            .Count(item => check.Fits(wanted, new CheckedValue(item, value.Path)));
        var least = Counts.Find(schema, "minContains") ?? 1;
        var most = Counts.Find(schema, "maxContains") ?? int.MaxValue;

        return check.Expect(
            count >= least && count <= most, value, "has too few or too many items that fit `contains`");
    }

    private static bool IsUnique(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        if (Find(schema, "uniqueItems") is not { ValueKind: JsonValueKind.True }) return true;

        var items = value.Json.EnumerateArray().ToList();

        return check.Expect(!items.Index().Any(HasTwin), value, "has the same item twice");

        bool HasTwin((int Index, JsonElement Item) entry)
        {
            foreach (var other in items.Skip(entry.Index + 1))
            {
                check.Work(1 + entry.Item.GetRawText().Length / 100);
                if (JsonElement.DeepEquals(entry.Item, other)) return true;
            }

            return false;
        }
    }
}
