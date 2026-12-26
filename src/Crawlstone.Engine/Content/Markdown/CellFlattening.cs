using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Content.Markdown;

/// <summary>
/// Makes every table cell one line: blocks become text with line breaks, code blocks inline code.
/// </summary>
public static class CellFlattening
{
    // The line break, the code and its text
    private const int NodesPerLine = 3;

    private const string Joined = "Code of many lines in a table was joined into one line.";

    public static void Flatten(IElement cell, PageBudget budget)
    {
        foreach (var block in cell.QuerySelectorAll("pre").ToList())
        {
            InlineLines(block, budget);
        }

        INode? blank = null;

        foreach (var block in cell.QuerySelectorAll("p,div,h1,h2,h3,h4,h5,h6,blockquote,section,article").ToList())
        {
            budget.Token.ThrowIfCancellationRequested();

            // The blank text before one empty block stands before the next one too, and is read once
            if (block.PreviousSibling is { } previous && previous != blank)
            {
                blank = string.IsNullOrWhiteSpace(previous.TextContent) ? previous : null;
                if (blank is null) block.Parent!.InsertBefore(cell.Owner!.CreateElement("br"), block);
            }

            block.Unwrap();
        }
    }

    // One inline code span for each line of the block
    private static void InlineLines(IElement block, PageBudget budget)
    {
        var owner = block.Owner!;
        var text = block.TextContent.ReplaceLineEndings("\n");
        var nodes = NodesPerLine * (long)text.Count(character => character == '\n');
        var isWithin = budget.TryAddNodes(nodes, Joined);
        var lines = isWithin ? text.Split('\n') : [text.Replace('\n', ' ')];

        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0) block.Parent!.InsertBefore(owner.CreateElement("br"), block);

            var code = owner.CreateElement("code");
            code.TextContent = lines[index];
            block.Parent!.InsertBefore(code, block);
        }

        block.Remove();
    }
}
