using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>The keywords that judge the same value by further schemas.</summary>
internal static class CombinedKeywords
{
    public static bool Fit(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        var fits = true;

        if (schema.TryGetProperty("$ref", out var reference))
            fits &= check.Judge(check.Resolve(reference.GetString()!), value);

        if (schema.TryGetProperty("allOf", out var all))
        {
            foreach (var part in all.EnumerateArray()) fits &= check.Judge(part, value);
        }

        if (schema.TryGetProperty("anyOf", out var any))
            fits &= check.Expect(
                any.EnumerateArray().Any(part => check.Fits(part, value)), value, "fits none of the `anyOf` schemas");

        if (schema.TryGetProperty("oneOf", out var one))
            fits &= check.Expect(
                one.EnumerateArray().Count(part => check.Fits(part, value)) == 1, value,
                "must fit exactly one of the `oneOf` schemas");

        if (schema.TryGetProperty("not", out var not))
            fits &= check.Expect(!check.Fits(not, value), value, "fits the schema under `not`");

        return fits & FitsCondition(check, schema, value);
    }

    private static bool FitsCondition(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        if (!schema.TryGetProperty("if", out var condition)) return true;

        var branch = check.Fits(condition, value) ? "then" : "else";

        return !schema.TryGetProperty(branch, out var next) || check.Judge(next, value);
    }
}
