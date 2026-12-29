namespace Crawlstone.Engine.Extraction.Answers;

// Passages of a page, shortened where a reader would stop
internal static class Passages
{
    // A stop further up would throw too much away
    private const double LeastShare = 0.5;

    private static readonly string[][] Stops = [["\n\n"], ["\n"], [". ", "! ", "? "], [" "]];

    public static string Shorten(string text, int length)
    {
        if (text.Length <= length) return text;

        var head = text.AsSpan(0, length);
        foreach (var stops in Stops)
        {
            var end = EndOf(head, stops);
            if (end > length * LeastShare) return text[..end].TrimEnd();
        }

        // Never through a surrogate pair
        return char.IsHighSurrogate(head[^1])
            ? text[..(length - 1)]
            : text[..length];
    }

    // Keeps the mark that ends a sentence
    private static int EndOf(ReadOnlySpan<char> head, string[] stops)
    {
        var end = -1;
        foreach (var stop in stops)
        {
            var at = head.LastIndexOf(stop, StringComparison.Ordinal);
            if (at >= 0) end = Math.Max(end, at + stop.TrimEnd().Length);
        }

        return end;
    }
}
