using System.Text;

namespace Flint.Features.Content.Markdown;

public static class MarkdownText
{
    // Shorter lines repeat for a reason, such as those of a song
    private const int LongRepeat = 60;

    /// <summary>`\n` line ends, at most one blank line between blocks, no trailing spaces, one final break.</summary>
    public static string Tidy(string markdown)
    {
        var tidy = new StringBuilder(markdown.Length);
        var fences = new MarkdownFences();
        var blank = false;
        var before = "";

        foreach (var line in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            var isCode = fences.Take(line);
            var text = isCode && fences.IsOpen ? line : line.TrimEnd();

            if (!isCode && text.Length == 0)
            {
                blank = tidy.Length > 0;
                continue;
            }

            // A caption or a teaser written once for each size of a screen
            if (!isCode && blank && text.Length >= LongRepeat && text == before) continue;

            before = text;
            if (blank) tidy.Append('\n');
            tidy.Append(text).Append('\n');
            blank = false;
        }

        return tidy.ToString();
    }

    /// <summary>The longest run of whole blocks within the size in UTF-8 bytes.</summary>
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

        // A single block larger than the limit is cut at a line, a single line at a character
        var length = block > 0 ? block : line > 0 ? line : CharactersWithin(markdown, maxBytes);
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
