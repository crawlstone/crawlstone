using System.Text.Json;
using System.Text.RegularExpressions;

namespace Flint.Features.Fetching.Browsing;

/// <summary>Reads what became of a caller's script: a word of the page's, or its result as `type:JSON`.</summary>
internal static partial class ScriptOutcome
{
    public const int MostCharacters = 1_000_000;

    public const string Threw = "threw";

    public const string TooLong = "tooLong";

    // Answers put a few levels around it, and both Flint and most clients stop at 64
    private const int MostLevels = 50;

    // What `typeof` says, and `null`
    private static readonly HashSet<string> Types =
        ["undefined", "null", "boolean", "number", "bigint", "string", "symbol", "function", "object"];

    /// <summary>The script's result, or a `ActionFailedException` when it has none that can be passed on.</summary>
    public static ScriptOutput Read(JsonElement outcome)
    {
        if (outcome.ValueKind is not JsonValueKind.String) throw Unreadable();

        var text = outcome.GetString()!;
        if (text is Threw) throw new ActionFailedException("threw an error");
        if (text is TooLong || text.Length > MostCharacters + 1 + Types.Max(type => type.Length))
            throw new ActionFailedException("returned more than 1 MB");

        var parts = text.Split(':', 2);
        if (!Types.Contains(parts[0])) throw Unreadable();

        var value = parts.Length > 1
            ? Parse(parts[1])
            : (JsonElement?)null;

        return new ScriptOutput(parts[0], value);
    }

    private static JsonElement Parse(string json)
    {
        // The parser takes it, and whoever reads that string later fails
        if (HalfCharacter().IsMatch(json)) throw new ActionFailedException("returned text that is not valid Unicode");

        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = MostLevels });

            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw new ActionFailedException($"returned a value nested more than {MostLevels} levels deep");
        }
    }

    private static ActionFailedException Unreadable() => new("returned something Flint cannot pass on");

    // Chrome writes half of a surrogate pair as an escape, and a whole one as it is
    [GeneratedRegex(@"(?<!\\)(\\\\)*\\ud[89a-f]")]
    private static partial Regex HalfCharacter();
}
