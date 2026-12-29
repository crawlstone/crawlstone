using System.Text;

namespace Crawlstone.Engine.Content.Markdown;

public static class MarkdownText
{
    /// <summary>
    /// Gives markdown <c>\n</c> line ends, single blank lines, no trailing spaces and one final break.
    /// </summary>
    public static string Tidy(string markdown)
    {
        var tidy = new StringBuilder(markdown.Length);
        var fences = new MarkdownFences();
        var blank = false;
        var before = "";
        var isAtImage = false;

        foreach (var line in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            var isCode = fences.Take(line);
            var text = isCode && fences.IsOpen ? line : line.TrimEnd();

            if (!isCode && text.Length == 0)
            {
                blank = tidy.Length > 0;
                continue;
            }

            // An image or its caption written once for each size of a screen
            if (!isCode && blank && text == before && (isAtImage || IsImage(text))) continue;

            isAtImage = IsImage(before);
            before = text;
            if (blank) tidy.Append('\n');
            tidy.Append(text).Append('\n');
            blank = false;
        }

        return tidy.ToString();
    }

    private static bool IsImage(string line) =>
        line.StartsWith("![", StringComparison.Ordinal) || line.StartsWith("[![", StringComparison.Ordinal);

    /// <summary>
    /// The longest run of whole blocks within the size in UTF-8 bytes.
    /// </summary>
    public static string Cut(string markdown, int maxBytes)
    {
        if (Encoding.UTF8.GetByteCount(markdown) <= maxBytes) return markdown;

        var fences = new MarkdownFences();
        var (position, bytes, block, line) = (0, 0, 0, 0);

        while (position < markdown.Length)
        {
            var end = markdown.IndexOf('\n', position) is var found and >= 0 ? found + 1 : markdown.Length;
            var text = markdown[position..end].TrimEnd('\n');
            bytes += Encoding.UTF8.GetByteCount(markdown.AsSpan(position, end - position));
            if (bytes > maxBytes) break;

            fences.Take(text);
            position = end;
            line = end;
            if (text.Length == 0 && !fences.IsOpen) block = end;
        }

        // A single block larger than the limit is cut at a line, a single line at a character, such as JSON in its fence
        var isOneLine = fences.IsOpen && markdown.IndexOf('\n') == line - 1;
        var length = block > 0 ? block : line > 0 && !isOneLine ? line : CharactersWithin(markdown, maxBytes);
        return markdown[..length].TrimEnd() + "\n";
    }

    private static int CharactersWithin(string text, int maxBytes)
    {
        var bytes = 0;
        var length = 0;

        foreach (var rune in text.EnumerateRunes())
        {
            bytes += rune.Utf8SequenceLength;
            if (bytes > maxBytes) break;

            length += rune.Utf16SequenceLength;
        }

        return length;
    }
}
