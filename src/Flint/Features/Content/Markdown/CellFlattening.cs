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
            var code = cell.Owner!.CreateElement("code");
            code.TextContent = block.TextContent.ReplaceLineEndings(" ");
            block.Parent?.ReplaceChild(code, block);
        }

        foreach (var block in cell.QuerySelectorAll("p,div,h1,h2,h3,h4,h5,h6,blockquote,section,article").ToList())
        {
            if (block.PreviousSibling is { } previous && previous.TextContent.Trim().Length > 0)
                block.Parent!.InsertBefore(cell.Owner!.CreateElement("br"), block);

            block.Unwrap();
        }
    }
}
