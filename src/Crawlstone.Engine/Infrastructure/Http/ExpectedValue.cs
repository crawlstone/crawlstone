using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Infrastructure.Http;

/// <summary>What belongs in a field, in words that complete "`field` must be ...".</summary>
internal static class ExpectedValue
{
    /// <summary>Null for a type without words. The value sent only tells a number too large from none.</summary>
    public static string? Of(JsonElement sent, JsonTypeInfo type)
    {
        if (type.Converter is IExplainedConverter converter) return converter.Expected;

        var kind = Nullable.GetUnderlyingType(type.Type) ?? type.Type;
        if (kind.IsEnum) return $"one of {ListOf(NamesOf(kind, type.Options))}";

        return kind switch
        {
            _ when kind == typeof(string) => "a text",
            _ when kind == typeof(bool) => "`true` or `false`",
            _ when kind == typeof(int) => NumberOf(sent, int.MinValue, int.MaxValue),
            _ when kind == typeof(long) => NumberOf(sent, long.MinValue, long.MaxValue),
            _ when kind == typeof(Uri) => "an address such as `https://example.org/`",
            _ when kind == typeof(DateOnly) => "a date such as `2026-12-31`",
            _ => null
        };
    }

    /// <summary>`a`, `b` and `c`.</summary>
    public static string ListOf(IEnumerable<string> names)
    {
        var quoted = names
            .Select(name => $"`{name}`")
            .ToList();

        return quoted is [.. var first, var last] && first.Count > 0
            ? $"{string.Join(", ", first)} and {last}"
            : string.Concat(quoted);
    }

    // As the wire has them, which an attribute may decide
    private static IEnumerable<string> NamesOf(Type kind, JsonSerializerOptions options) =>
        Enum.GetValues(kind)
            .Cast<object>()
            .Select(value => JsonSerializer.SerializeToElement(value, kind, options).GetString()!);

    private static string NumberOf(JsonElement sent, long min, long max)
    {
        var digits = sent.ValueKind is JsonValueKind.Number
            ? sent.GetRawText()
            : "";
        if (!digits.TrimStart('-').All(char.IsAsciiDigit) || digits.Length == 0) return "a whole number";

        return digits.StartsWith('-')
            ? string.Create(CultureInfo.InvariantCulture, $"a whole number of at least {min}")
            : string.Create(CultureInfo.InvariantCulture, $"a whole number of at most {max}");
    }
}
