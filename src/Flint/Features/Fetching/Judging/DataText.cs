namespace Flint.Features.Fetching.Judging;

/// <summary>
/// Counts the running text in the data a page brings for its script: the JSON of Nuxt, Next.js and the like. Each
/// sentence counts once. It reads the page from start to end in linear time.
/// </summary>
internal static class DataText
{
    // Shorter ones are labels, longer ones whole documents or code
    private const int ShortestSentence = 40;

    private const int LongestSentence = 20_000;

    private const int SpacesOfSentence = 4;

    // Of the scripts without spaces between their words, all behind the Thai letters
    private const char FirstUnspaced = '\u0E00';

    private const int UnspacedOfSentence = 20;

    private const string End = "</script";

    public static int CountIn(string html)
    {
        var count = 0;
        var sentences = new HashSet<int>();

        for (var start = NextScript(html, 0); start >= 0; start = NextScript(html, start))
        {
            var content = html.IndexOf('>', start) + 1;
            if (content == 0) break;

            var end = html.IndexOf(End, content, StringComparison.OrdinalIgnoreCase);
            if (end < 0) end = html.Length;

            // What search engines read stands on the page as well
            var tag = html.AsSpan(start, content - start);
            var isForSearch = tag.Contains("ld+json", StringComparison.OrdinalIgnoreCase);
            if (!isForSearch) count += CountStrings(html.AsSpan(content, end - content), sentences);
            start = end;
        }

        return count;
    }

    private static int NextScript(string html, int start) =>
        html.IndexOf("<script", start, StringComparison.OrdinalIgnoreCase);

    private static int CountStrings(ReadOnlySpan<char> script, HashSet<int> sentences)
    {
        var count = 0;

        while (script.IndexOf('"') is var quote and >= 0)
        {
            script = script[(quote + 1)..];
            var length = LengthOfString(script);
            var text = script[..length];
            if (IsSentence(text) && sentences.Add(string.GetHashCode(text))) count += LettersOf(text);

            script = script[Math.Min(length + 1, script.Length)..];
        }

        return count;
    }

    private static int LengthOfString(ReadOnlySpan<char> text)
    {
        var position = 0;

        while (text[position..].IndexOfAny('"', '\\') is var next and >= 0)
        {
            position += next;
            if (text[position] == '"') return position;

            position = Math.Min(position + 2, text.Length);
        }

        return text.Length;
    }

    private static bool IsSentence(ReadOnlySpan<char> text)
    {
        if (text.Length is < ShortestSentence or > LongestSentence) return false;
        if (text.ContainsAny('{', '}', '=')) return false;

        var unspaced = 0;
        foreach (var character in text)
        {
            if (character >= FirstUnspaced) unspaced++;
        }

        return text.Count(' ') >= SpacesOfSentence || unspaced >= UnspacedOfSentence;
    }

    // Without its tags, and with an escape as the one letter it is
    private static int LettersOf(ReadOnlySpan<char> text)
    {
        var count = 0;
        var isTag = false;

        for (var position = 0; position < text.Length; position++)
        {
            var character = text[position];
            if (character == '\\' && position + 1 < text.Length) position += text[position + 1] == 'u' ? 5 : 1;

            if (character == '<') isTag = true;
            if (!isTag) count++;
            if (character == '>') isTag = false;
        }

        return count;
    }
}
