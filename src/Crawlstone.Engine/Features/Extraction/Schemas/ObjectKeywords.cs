using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>The keywords about the properties of an object.</summary>
internal static class ObjectKeywords
{
    // Stands in a path for a name that only the model knows
    private const string Unknown = "*";

    public static bool Fit(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        var count = value.Json.GetPropertyCount();
        var limits = new CountKeywords("minProperties", "maxProperties", count, "properties");
        var fits = HasRequired(check, schema, value)
            & HasDependents(check, schema, value)
            & Counts.Fit(check, schema, value, limits);

        foreach (var member in value.Json.EnumerateObject())
        {
            fits &= FitsMember(check, schema, value, member);
        }

        return fits;
    }

    private static bool HasRequired(SchemaCheck check, JsonElement schema, CheckedValue value) =>
        !schema.TryGetProperty("required", out var required) || HasAll(check, required, value);

    private static bool HasAll(SchemaCheck check, JsonElement names, CheckedValue value)
    {
        var fits = true;

        foreach (var name in names.EnumerateArray().Select(name => name.GetString()!))
        {
            check.Work();
            fits &= check.Expect(
                value.Json.TryGetProperty(name, out _), value, $"needs the property `{CheckedValue.Shorten(name)}`");
        }

        return fits;
    }

    private static bool HasDependents(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        var fits = true;

        if (schema.TryGetProperty("dependentRequired", out var names))
        {
            foreach (var trigger in PresentOf(names, value)) fits &= HasAll(check, trigger.Value, value);
        }

        if (schema.TryGetProperty("dependentSchemas", out var schemas))
        {
            foreach (var trigger in PresentOf(schemas, value)) fits &= check.Judge(trigger.Value, value);
        }

        return fits;
    }

    private static IEnumerable<JsonProperty> PresentOf(JsonElement triggers, CheckedValue value) =>
        triggers
            .EnumerateObject()
            .Where(trigger => value.Json.TryGetProperty(trigger.Name, out _));

    private static bool FitsMember(SchemaCheck check, JsonElement schema, CheckedValue value, JsonProperty member)
    {
        check.Work();
        var (fits, isKnown) = (true, false);

        if (schema.TryGetProperty("propertyNames", out var names))
            fits &= check.Expect(
                check.Fits(names, value.Member(Unknown, JsonSerializer.SerializeToElement(member.Name))), value,
                "has a property whose name is not allowed");

        if (schema.TryGetProperty("properties", out var known) && known.TryGetProperty(member.Name, out var own))
        {
            isKnown = true;
            fits &= check.Judge(own, value.Member(member.Name, member.Value));
        }

        if (schema.TryGetProperty("patternProperties", out var patterns))
        {
            foreach (var pattern in patterns.EnumerateObject())
            {
                check.Work();
                if (!check.Patterns.IsMatch(member.Name, pattern.Name)) continue;

                isKnown = true;
                fits &= check.Judge(pattern.Value, value.Member(Unknown, member.Value));
            }
        }

        if (isKnown || !schema.TryGetProperty("additionalProperties", out var others)) return fits;

        return others.ValueKind is JsonValueKind.False
            ? check.Expect(false, value, "has a property the schema does not allow")
            : fits & check.Judge(others, value.Member(Unknown, member.Value));
    }
}
