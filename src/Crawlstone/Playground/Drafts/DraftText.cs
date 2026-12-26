using System.Globalization;
using Crawlstone.Engine.Features;

namespace Crawlstone.Playground.Drafts;

// How the text of a field is read and written
internal static class DraftText
{
    private const StringSplitOptions Trimmed =
        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;

    public static string[] LinesOf(string text) => text.Split(['\r', '\n'], Trimmed);

    // One per line, or several with commas between them
    public static string[] WordsOf(string text) => text.Split(['\r', '\n', ','], Trimmed);

    public static string? OrNull(string text) =>
        string.IsNullOrWhiteSpace(text)
            ? null
            : text.Trim();

    /// <summary>
    /// The whole number a field holds, null for an empty one and for anything else.
    /// </summary>
    public static int? NumberOf(string text) =>
        int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;

    public static string Written(int number) => number.ToString(CultureInfo.InvariantCulture);
}
