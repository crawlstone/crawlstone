using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// A table cell is one line: blocks become their text with line breaks between them, code blocks inline code
public static class CellFlattening
{
    public static void Flatten(IElement cell)
    {
        foreach (var block in cell.QuerySelectorAll("pre").ToList())
        {
            InlineLines(block);
        }

        foreach (var block in cell.QuerySelectorAll("p,div,h1,h2,h3,h4,h5,h6,blockquote,section,article").ToList())
        {
            if (block.PreviousSibling is { } previous && previous.TextContent.Trim().Length > 0)
                block.Parent!.InsertBefore(cell.Owner!.CreateElement("br"), block);

            block.Unwrap();
        }
    }

    // One inline code span for each line of the block
    private static void InlineLines(IElement block)
    {
        var owner = block.Owner!;
        var lines = block.TextContent.ReplaceLineEndings("\n").Split('\n');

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
