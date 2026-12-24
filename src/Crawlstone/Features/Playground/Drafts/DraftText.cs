using Crawlstone.Engine.Features;

namespace Crawlstone.Features.Playground.Drafts;

// How a field holds more than one value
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
}
