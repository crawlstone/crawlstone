using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>The keywords about a single value: its type, its choices, numbers and strings.</summary>
internal static class ValueKeywords
{
    private const int MaxNamedChoices = 300;

    public static bool Fit(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        // A value of the wrong type breaks every other rule as well, and saying so helps nobody
        if (!HasType(check, schema, value)) return false;

        return IsChoice(check, schema, value)
            & (value.Json.ValueKind is not JsonValueKind.Number || IsInRange(check, schema, value))
            & (value.Json.ValueKind is not JsonValueKind.String || IsText(check, schema, value));
    }

    private static bool HasType(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        if (!schema.TryGetProperty("type", out var type)) return true;

        string[] names = type.ValueKind is JsonValueKind.Array
            ? [.. type.EnumerateArray().Select(name => name.GetString()!)]
            : [type.GetString()!];

        return names.Any(name => IsOfType(value.Json, name))
            || check.Expect(false, value, $"must be of type {string.Join(" or ", names)}");
    }

    private static bool IsOfType(JsonElement value, string type) =>
        type switch
        {
            "string" => value.ValueKind is JsonValueKind.String,
            "number" => value.ValueKind is JsonValueKind.Number,
            "integer" => value.ValueKind is JsonValueKind.Number && double.IsInteger(value.GetDouble()),
            "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
            "object" => value.ValueKind is JsonValueKind.Object,
            "array" => value.ValueKind is JsonValueKind.Array,
            _ => value.ValueKind is JsonValueKind.Null
        };

    private static bool IsChoice(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        if (schema.TryGetProperty("const", out var only) && !IsSame(check, value.Json, only))
            return check.Expect(false, value, $"must be {Named(only)}");

        if (schema.TryGetProperty("enum", out var choices)
            && !choices.EnumerateArray().Any(choice => IsSame(check, value.Json, choice)))
            return check.Expect(false, value, $"must be one of {Named(choices)}");

        return true;
    }

    private static bool IsSame(SchemaCheck check, JsonElement value, JsonElement expected)
    {
        check.Work(SchemaCheck.StepsFor(value) + SchemaCheck.StepsFor(expected));

        return JsonElement.DeepEquals(value, expected);
    }

    private static string Named(JsonElement expected)
    {
        var text = expected.GetRawText();

        return text.Length > MaxNamedChoices
            ? "the values the schema names"
            : text;
    }

    private static bool IsInRange(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        var number = value.Json;

        return Compare("minimum", (order, _) => order >= 0, "must be at least")
            & Compare("maximum", (order, _) => order <= 0, "must be at most")
            & Compare("exclusiveMinimum", (order, _) => order > 0, "must be more than")
            & Compare("exclusiveMaximum", (order, _) => order < 0, "must be less than")
            & Compare("multipleOf", (_, step) => IsMultiple(number, step), "must be a multiple of");

        bool Compare(string keyword, Func<int, JsonElement, bool> isRight, string rule) =>
            !schema.TryGetProperty(keyword, out var limit)
            || isRight(Order(number, limit), limit)
            || check.Expect(false, value, $"{rule} {limit.GetRawText()}");
    }

    private static int Order(JsonElement left, JsonElement right) =>
        left.TryGetDecimal(out var a) && right.TryGetDecimal(out var b)
            ? a.CompareTo(b)
            : left.GetDouble().CompareTo(right.GetDouble());

    private static bool IsMultiple(JsonElement number, JsonElement step) =>
        number.TryGetDecimal(out var value) && step.TryGetDecimal(out var size) && size > 0
            ? value % size == 0
            : double.IsInteger(number.GetDouble() / step.GetDouble());

    private static bool IsText(SchemaCheck check, JsonElement schema, CheckedValue value)
    {
        var text = value.Json.GetString()!;
        check.Work(SchemaCheck.StepsFor(value.Json));

        // In characters as a reader counts them, not in halves of a surrogate pair
        var length = text.EnumerateRunes().Count();

        return Counts.Fit(check, schema, value, new CountKeywords("minLength", "maxLength", length, "characters"))
            & (!schema.TryGetProperty("pattern", out var pattern) || Matches(pattern.GetString()!));

        bool Matches(string expression) =>
            check.Expect(check.Patterns.IsMatch(text, expression), value, "must match the pattern of the schema");
    }
}
