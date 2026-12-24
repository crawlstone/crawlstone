using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

internal static class Counts
{
    public static bool Fit(SchemaCheck check, JsonElement schema, CheckedValue value, CountKeywords keywords)
    {
        var least = Find(schema, keywords.Least) ?? 0;
        var most = Find(schema, keywords.Most) ?? int.MaxValue;

        return check.Expect(keywords.Count >= least, value, $"needs at least {least} {keywords.Unit}")
            & check.Expect(keywords.Count <= most, value, $"can have up to {most} {keywords.Unit}");
    }

    public static int? Find(JsonElement schema, string keyword) =>
        schema.TryGetProperty(keyword, out var limit)
            ? limit.GetInt32()
            : null;
}
