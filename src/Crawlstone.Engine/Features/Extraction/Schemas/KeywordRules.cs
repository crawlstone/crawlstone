using System.Text.Json;
using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>What the keywords of one schema may say; the schemas inside it are judged by themselves.</summary>
internal static class KeywordRules
{
    private static readonly string[] Numbers =
        ["minimum", "maximum", "exclusiveMinimum", "exclusiveMaximum", "multipleOf"];

    private static readonly string[] Counts =
    [
        "minLength", "maxLength", "minItems", "maxItems", "minProperties", "maxProperties", "minContains",
        "maxContains"
    ];

    private static readonly string[] Choices = ["allOf", "anyOf", "oneOf"];

    // Each type there is, once
    private const int MostTypes = 7;

    // As the end of a sentence that starts with the schema's place, or null
    public static string? ProblemOf(JsonElement schema)
    {
        if (SchemaKeywords.FindUnsupported(schema) is { } unsupported)
            return $"uses `{unsupported}`, which Crawlstone can't check";

        var malformed = SchemaKeywords.FindMalformed(schema)
            ?? Numbers.FirstOrDefault(name => IsWrong(schema, name, IsNumber))
            ?? Counts.FirstOrDefault(name => IsWrong(schema, name, IsCount))
            ?? FindWrong(schema);

        return malformed is null
            ? null
            : $"has a `{malformed}` that is not allowed";
    }

    private static string? FindWrong(JsonElement schema)
    {
        if (IsWrong(schema, "type", IsType)) return "type";
        if (IsWrong(schema, "required", IsNames)) return "required";
        if (IsWrong(schema, "pattern", IsPattern)) return "pattern";
        if (IsWrong(schema, "multipleOf", value => value.GetDouble() > 0)) return "multipleOf";
        if (IsWrong(schema, "enum", IsFilledList)) return "enum";
        if (IsWrong(schema, "uniqueItems", value => value.ValueKind is JsonValueKind.True or JsonValueKind.False))
            return "uniqueItems";
        if (IsWrong(schema, "dependentRequired", IsNamesByName)) return "dependentRequired";

        // Nothing fits one of no schemas
        if (Choices.FirstOrDefault(name => IsWrong(schema, name, IsFilledList)) is { } empty) return empty;

        // Its names are patterns
        return IsWrong(schema, "patternProperties", HasPatternsAsNames) ? "patternProperties" : null;
    }

    private static bool IsWrong(JsonElement schema, string name, Func<JsonElement, bool> isRight) =>
        schema.TryGetProperty(name, out var value) && !isRight(value);

    private static bool IsNumber(JsonElement value) =>
        value.ValueKind is JsonValueKind.Number && double.IsFinite(value.GetDouble());

    private static bool IsCount(JsonElement value) =>
        value.ValueKind is JsonValueKind.Number && value.TryGetInt32(out var count) && count >= 0;

    private static bool IsType(JsonElement value) =>
        value.ValueKind is JsonValueKind.Array
            ? value.GetArrayLength() is > 0 and <= MostTypes && value.EnumerateArray().All(IsTypeName)
            : IsTypeName(value);

    private static bool IsTypeName(JsonElement value) =>
        value.ValueKind is JsonValueKind.String && SchemaKeywords.Types.Contains(value.GetString());

    private static bool IsFilledList(JsonElement value) =>
        value.ValueKind is JsonValueKind.Array && value.GetArrayLength() > 0;

    private static bool IsNames(JsonElement value) =>
        value.ValueKind is JsonValueKind.Array
        && value.EnumerateArray().All(name => name.ValueKind is JsonValueKind.String);

    private static bool IsNamesByName(JsonElement value) =>
        value.ValueKind is JsonValueKind.Object && value.EnumerateObject().All(member => IsNames(member.Value));

    private static bool IsPattern(JsonElement value) =>
        value.ValueKind is JsonValueKind.String && IsPattern(value.GetString()!);

    private static bool HasPatternsAsNames(JsonElement value) =>
        value.EnumerateObject().All(member => IsPattern(member.Name));

    private static bool IsPattern(string text)
    {
        try
        {
            return text.Length <= SchemaPatterns.MaxLength && SchemaPatterns.Create(text) is not null;
        }
        catch (RegexParseException)
        {
            return false;
        }
    }
}
