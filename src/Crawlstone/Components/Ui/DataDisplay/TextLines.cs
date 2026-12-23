namespace Crawlstone.Components.Ui.DataDisplay;

internal static class TextLines
{
    // A final line break ends the last line rather than starting an empty one, as in a file, so "" has no lines
    public static string[] Of(string text)
    {
        var lines = text
            .ReplaceLineEndings("\n")
            .Split('\n');

        return lines[^1].Length == 0
            ? lines[..^1]
            : lines;
    }
}
