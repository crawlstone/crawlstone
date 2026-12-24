using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>Where a JSON Schema holds further ones, and what Crawlstone can't check.</summary>
internal static class SchemaKeywords
{
    public static readonly string[] Types =
        ["string", "number", "integer", "boolean", "object", "array", "null"];

    // Refused rather than ignored: an answer would pass that breaks them
    private static readonly string[] Unsupported =
        ["$dynamicRef", "$recursiveRef", "dependencies", "unevaluatedItems", "unevaluatedProperties"];

    private static readonly string[] Definitions = ["$defs", "definitions"];

    private static readonly string[] Members = ["properties", "patternProperties"];

    // These judge the same value as the schema they stand in, so a ring of them would never end
    private static readonly string[] SamePlace = ["not", "if", "then", "else"];

    private static readonly string[] SamePlaceLists = ["allOf", "anyOf", "oneOf"];

    private static readonly string[] Inner =
        ["additionalProperties", "propertyNames", "additionalItems", "contains"];

    public static string? FindUnsupported(JsonElement schema) =>
        Unsupported.FirstOrDefault(name => schema.TryGetProperty(name, out _));

    /// <summary>The schemas right inside this one. A keyword of the wrong form is left to the rules.</summary>
    public static IEnumerable<SubSchema> InsideOf(JsonElement schema)
    {
        foreach (var part in ByName(schema, Definitions.Concat(Members), isSamePlace: false)) yield return part;
        foreach (var part in ByName(schema, ["dependentSchemas"], isSamePlace: true)) yield return part;

        foreach (var part in Listed(schema, SamePlaceLists, isSamePlace: true)) yield return part;
        foreach (var part in Listed(schema, ["prefixItems", "items"], isSamePlace: false)) yield return part;

        foreach (var part in Single(schema, SamePlace, isSamePlace: true)) yield return part;
        foreach (var part in Single(schema, Inner, isSamePlace: false)) yield return part;

        // A list of them is the older way to write `prefixItems`
        if (schema.TryGetProperty("items", out var items) && items.ValueKind is not JsonValueKind.Array)
            yield return new SubSchema("/items", items, IsSamePlace: false);
    }

    /// <summary>What is wrong with the form of a keyword that holds schemas.</summary>
    public static string? FindMalformed(JsonElement schema)
    {
        var maps = Definitions
            .Concat(Members)
            .Append("dependentSchemas")
            .FirstOrDefault(name => IsOtherThan(schema, name, JsonValueKind.Object));

        return maps ?? SamePlaceLists
            .Append("prefixItems")
            .FirstOrDefault(name => IsOtherThan(schema, name, JsonValueKind.Array));
    }

    private static bool IsOtherThan(JsonElement schema, string name, JsonValueKind kind) =>
        schema.TryGetProperty(name, out var value) && value.ValueKind != kind;

    private static IEnumerable<SubSchema> ByName(JsonElement schema, IEnumerable<string> names, bool isSamePlace) =>
        from name in names
        let map = Find(schema, name, JsonValueKind.Object)
        where map is not null
        from member in map.Value.EnumerateObject()
        select new SubSchema($"/{name}/{SchemaPointer.Escape(member.Name)}", member.Value, isSamePlace);

    private static IEnumerable<SubSchema> Listed(JsonElement schema, IEnumerable<string> names, bool isSamePlace) =>
        from name in names
        let list = Find(schema, name, JsonValueKind.Array)
        where list is not null
        from item in list.Value.EnumerateArray().Index()
        select new SubSchema($"/{name}/{item.Index}", item.Item, isSamePlace);

    private static IEnumerable<SubSchema> Single(JsonElement schema, IEnumerable<string> names, bool isSamePlace) =>
        from name in names
        where schema.TryGetProperty(name, out _)
        select new SubSchema($"/{name}", schema.GetProperty(name), isSamePlace);

    private static JsonElement? Find(JsonElement schema, string name, JsonValueKind kind) =>
        schema.TryGetProperty(name, out var value) && value.ValueKind == kind
            ? value
            : null;
}
