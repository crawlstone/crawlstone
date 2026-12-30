using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Crawlstone.Dashboard.Formats;

/// <summary>
/// JSON as a person reads it: indented, with its own letters.
/// To be shown as text alone.
/// </summary>
public static partial class JsonLines
{
    private static readonly JsonSerializerOptions Indented =
        new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Of(JsonElement json) => WithEmoji(JsonSerializer.Serialize(json, Indented));

    /// <summary>
    /// Indents a JSON text, and leaves what is no JSON, such as a text the log cut, as it is.
    /// </summary>
    public static string Of(string text)
    {
        try
        {
            using var json = JsonDocument.Parse(text);
            return Of(json.RootElement);
        }
        catch (JsonException)
        {
            return text;
        }
    }

    // The encoder escapes whatever takes two halves
    private static string WithEmoji(string json) =>
        Pair().Replace(json, pair => $"{LetterOf(pair.Groups["high"])}{LetterOf(pair.Groups["low"])}");

    private static char LetterOf(Group code) =>
        (char)int.Parse(code.ValueSpan, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    // Not after a backslash that is itself escaped: there the letters stand for themselves
    [GeneratedRegex(
        @"(?<=(?<!\\)(?:\\\\)*)\\u(?<high>D[89AB][0-9A-F]{2})\\u(?<low>D[C-F][0-9A-F]{2})",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Pair();
}
