using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// A table cell is one line: blocks become their text with line breaks between them, code blocks inline code
public static class CellFlattening
{
    // The line break, the code and its text
    private const int NodesPerLine = 3;

    public static void Flatten(IElement cell, PageBudget budget)
    {
        foreach (var block in cell.QuerySelectorAll("pre").ToList())
        {
            InlineLines(block, budget);
        }

        foreach (var block in cell.QuerySelectorAll("p,div,h1,h2,h3,h4,h5,h6,blockquote,section,article").ToList())
        {
            if (block.PreviousSibling is { } previous && previous.TextContent.Trim().Length > 0)
                block.Parent!.InsertBefore(cell.Owner!.CreateElement("br"), block);

            block.Unwrap();
        }
    }

    // One inline code span for each line of the block
    private static void InlineLines(IElement block, PageBudget budget)
    {
        var owner = block.Owner!;
        var text = block.TextContent.ReplaceLineEndings("\n");
        var isWithin = budget.TryAddNodes(NodesPerLine * (long)text.Count(character => character == '\n'));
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
