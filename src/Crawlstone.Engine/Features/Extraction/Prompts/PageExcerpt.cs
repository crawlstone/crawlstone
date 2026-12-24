namespace Crawlstone.Engine.Features.Extraction.Prompts;

/// <summary>As much of a page as fits, cut between two blocks where there is one near the limit.</summary>
internal sealed record PageExcerpt(string Text, bool IsCut)
{
    // A cut further up would throw too much away
    private const double LeastShare = 0.5;

    public static PageExcerpt Of(string markdown, int tokens)
    {
        var length = TextSize.FittingLength(markdown, tokens);
        if (length == markdown.Length) return new PageExcerpt(markdown, IsCut: false);

        return new PageExcerpt(markdown[..EndWithin(markdown, length)].TrimEnd(), IsCut: true);
    }

    private static int EndWithin(string markdown, int length)
    {
        var head = markdown.AsSpan(0, length);
        var least = (int)(length * LeastShare);

        var block = head.LastIndexOf("\n\n");
        if (block > least) return block;

        var line = head.LastIndexOf('\n');
        if (line > least) return line;

        // Never through a surrogate pair
        return length > 0 && char.IsHighSurrogate(head[^1])
            ? length - 1
            : length;
    }
}
