using System.Text;
using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// Reads the text of a code block as it shows, with line breaks from &lt;br&gt;, line elements and table rows.
/// </summary>
public static class CodeText
{
    public static string Of(IElement block, CancellationToken cancellationToken)
    {
        var text = new StringBuilder();
        // An element comes up again with the length the text had before it
        var pending = new Stack<(INode Node, int? Start)>();
        PushChildren(block, pending);

        while (pending.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (next.Node)
            {
                case IText node:
                    text.Append(node.Data);
                    break;

                case IElement { LocalName: "br" }:
                    text.Append('\n');
                    break;

                case IElement element when next.Start is { } start:
                    EndLine(element, start, text);
                    break;

                case IElement element:
                    if (IsBlock(element) && text.Length > 0 && text[^1] != '\n') text.Append('\n');
                    pending.Push((element, text.Length));
                    PushChildren(element, pending);
                    break;
            }
        }

        return text.ToString();
    }

    private static void PushChildren(INode node, Stack<(INode Node, int? Start)> pending)
    {
        for (var index = node.ChildNodes.Length - 1; index >= 0; index--)
        {
            pending.Push((node.ChildNodes[index], null));
        }
    }

    // An empty line element is a blank line of its own
    private static void EndLine(IElement element, int start, StringBuilder text)
    {
        if (!IsLine(element) || (text.Length > start && text[^1] == '\n')) return;
        if (element.NextSibling is IText following && following.Data.StartsWith('\n')) return;

        text.Append('\n');
    }

    private static bool IsBlock(IElement element) => element.LocalName is "div" or "li" or "tr" or "p";

    private static bool IsLine(IElement element) =>
        IsBlock(element)
        || element.ClassList.Contains("line")
        || element.ClassList.Contains("code-line");
}
