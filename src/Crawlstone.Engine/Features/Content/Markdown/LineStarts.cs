using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.Markdown;

/// <summary>
/// Counts what lists and quotes add in front of each Markdown line.
/// Each level stands again before every line inside it, which many blank code lines multiply.
/// </summary>
public static class LineStarts
{
    // What one level writes, such as the four spaces of a list
    private const int CharactersPerLevel = 4;

    /// <summary>
    /// How many characters at most the Markdown of this body adds in front of its lines.
    /// </summary>
    public static long LengthOf(IElement body, CancellationToken cancellationToken)
    {
        var length = 0L;
        var pending = new Stack<(INode Node, int Level)>();
        pending.Push((body, 0));

        while (pending.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var level = next.Node is IElement { LocalName: "li" or "blockquote" } ? next.Level + 1 : next.Level;
            if (level > 0) length += CharactersPerLevel * (long)level * LinesOf(next.Node);

            for (var index = next.Node.ChildNodes.Length - 1; index >= 0; index--)
            {
                pending.Push((next.Node.ChildNodes[index], level));
            }
        }

        return length;
    }

    private static int LinesOf(INode node) =>
        node switch
        {
            IText { ParentElement.LocalName: "code" or "pre" } text => text.Data.Count(character => character == '\n'),

            IElement { LocalName: "li" or "p" or "div" or "br" or "tr" or "pre" } => 1,

            _ => 0
        };
}
