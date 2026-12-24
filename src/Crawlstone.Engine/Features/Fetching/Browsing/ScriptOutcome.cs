using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>Reads what became of a caller's script: a word of the page's, or its result as `type:JSON`.</summary>
internal static class ScriptOutcome
{
    public const int MostCharacters = 1_000_000;

    // Its kind and line go on behind it
    public const string Threw = "threw:";

    public const string TooLong = "tooLong";

    public const string Garbled = "garbled";

    // Answers put a few levels around it, and both Crawlstone and most clients stop at 64
    private const int MostLevels = 50;

    // What `typeof` says, and `null`
    private static readonly HashSet<string> Types =
        ["undefined", "null", "boolean", "number", "bigint", "string", "symbol", "function", "object"];

    // A script can name an error as it likes, so only what an engine throws is repeated
    private static readonly HashSet<string> Errors =
    [
        "TypeError", "ReferenceError", "SyntaxError", "RangeError", "URIError", "InvalidStateError", "NotFoundError",
        "NotAllowedError", "NotSupportedError", "SecurityError", "NetworkError", "AbortError", "TimeoutError"
    ];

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
        if (text.StartsWith(Threw, StringComparison.Ordinal)) throw new ActionFailedException(ErrorOf(text));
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

    // Never the words: they stand in the log too, and can hold a password the script was given
    private static string ErrorOf(string text)
    {
        var parts = text[Threw.Length..].Split(':');
        var kind = Errors.Contains(parts[0]) ? parts[0] : null;
        var isInScript = int.TryParse(parts[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var at) && at > 0;
        var line = isInScript ? $"line {at}" : null;

        string[] known = [.. new[] { kind, line }.OfType<string>()];

        return known is []
            ? "threw an error"
            : $"threw an error ({string.Join(", ", known)})";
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
        }
    }

    private static ActionFailedException Unreadable() => new("returned something Crawlstone cannot pass on");

    private static ActionFailedException NotUnicode() => new("returned text that is not valid Unicode");
}
