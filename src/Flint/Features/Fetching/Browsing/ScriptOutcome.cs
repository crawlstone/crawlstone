using System.Text;
using System.Text.Json;

namespace Flint.Features.Fetching.Browsing;

/// <summary>Reads what became of a caller's script: a word of the page's, or its result as `type:JSON`.</summary>
internal static class ScriptOutcome
{
    public const int MostCharacters = 1_000_000;

    public const string Threw = "threw";

    public const string TooLong = "tooLong";

    public const string Garbled = "garbled";

    // Answers put a few levels around it, and both Flint and most clients stop at 64
    private const int MostLevels = 50;

    // JavaScript's own numbers stay far below. `JSON.rawJSON` writes any, and Postgres refuses the longest
    private const int LongestNumber = 1_000;

    private const int LongestExponent = 3;

    // What `typeof` says, and `null`
    private static readonly HashSet<string> Types =
        ["undefined", "null", "boolean", "number", "bigint", "string", "symbol", "function", "object"];

    /// <summary>The script's result, or a `ActionFailedException` when it has none that can be passed on.</summary>
    public static ScriptOutput Read(JsonElement outcome)
    {
        try
        {
            return OutputOf(outcome);
        }
        catch (InvalidOperationException)
        {
            throw NotUnicode();
        }
    }

    private static ScriptOutput OutputOf(JsonElement outcome)
    {
        if (outcome.ValueKind is not JsonValueKind.String) throw Unreadable();

        var text = outcome.GetString()!;
        if (text is Threw) throw new ActionFailedException("threw an error");
        if (text is Garbled) throw NotUnicode();
        if (text is TooLong || text.Length > MostCharacters + 1 + Types.Max(type => type.Length))
            throw new ActionFailedException("returned more than 1 MB");

        var parts = text.Split(':', 2);
        if (!Types.Contains(parts[0])) throw Unreadable();

        var value = parts.Length > 1
            ? Parse(Encoding.UTF8.GetBytes(parts[1]))
            : (JsonElement?)null;

        return new ScriptOutput(parts[0], value);
    }

    private static JsonElement Parse(byte[] json)
    {
        try
        {
            EnsureReadable(json);
            using var document = JsonDocument.Parse(json);

            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw new ActionFailedException($"returned a value nested more than {MostLevels} levels deep");
        }
    }

    // The parser takes half of a surrogate pair in every way to write it, and whoever reads the string later fails
    private static void EnsureReadable(byte[] json)
    {
        var options = new JsonReaderOptions
        {
            MaxDepth = MostLevels
        };

        var reader = new Utf8JsonReader(json, options);

        while (reader.Read())
        {
            if (reader.ValueIsEscaped) reader.GetString();
            if (reader.TokenType is JsonTokenType.Number && IsTooLong(reader.ValueSpan))
                throw new ActionFailedException("returned a number that is too large or too long");
        }
    }

    private static bool IsTooLong(ReadOnlySpan<byte> number)
    {
        var exponentAt = number.IndexOfAny("eE"u8);
        if (exponentAt < 0) return number.Length > LongestNumber;

        var exponent = number[(exponentAt + 1)..].TrimStart("+-0"u8);

        return exponentAt > LongestNumber || exponent.Length > LongestExponent;
    }

    private static ActionFailedException Unreadable() => new("returned something Flint cannot pass on");

    private static ActionFailedException NotUnicode() => new("returned text that is not valid Unicode");
}
