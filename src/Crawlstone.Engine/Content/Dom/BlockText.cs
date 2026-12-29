using System.Text;
using AngleSharp.Dom;

namespace Crawlstone.Engine.Content.Dom;

/// <summary>
/// Reads text with a line break between two blocks, so the words of one never run into those of the next.
/// </summary>
public static class BlockText
{
    private static readonly HashSet<string> Inline =
    [
        "a", "abbr", "b", "bdi", "bdo", "big", "cite", "code", "data", "del", "dfn", "em", "font", "i", "ins", "kbd",
        "label", "mark", "q", "s", "samp", "small", "span", "strong", "sub", "sup", "time", "tt", "u", "var", "wbr"
    ];

    public static string Of(INode root, CancellationToken cancellationToken)
    {
        var text = new StringBuilder();
        var pending = new Stack<INode?>();
        pending.Push(root);

        while (pending.TryPop(out var node))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (node is IText { Data: var data })
            {
                text.Append(data);
                continue;
            }

            // Null stands for the end of a block
            var isBlock = node is null || (node is IElement element && !Inline.Contains(element.LocalName));
            if (isBlock) text.Append('\n');
            if (node is null) continue;
            if (isBlock) pending.Push(null);

            for (var index = node.ChildNodes.Length - 1; index >= 0; index--)
            {
                pending.Push(node.ChildNodes[index]);
            }
        }

        return text.ToString();
    }
}
