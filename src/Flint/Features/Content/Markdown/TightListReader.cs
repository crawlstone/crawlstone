using AngleSharp.Dom;
using ReverseMarkdown.Dom;
using ReverseMarkdown.Readers;

namespace Flint.Features.Content.Markdown;

// A list whose items hold blank lines between them reads as paragraphs, not as a list. The converter's own reader makes
// one of every item with a paragraph, and to look for its lists afterwards takes the depth of the page for each node
public sealed class TightListReader(bool isOrdered) : IMdReader
{
    public void Read(IElement element, ReaderContext ctx)
    {
        var list = new MdList
        {
            Tight = true,
            Ordered = isOrdered,
            SourceTag = element.LocalName
        };
        if (isOrdered && int.TryParse(element.GetAttribute("start"), out var start)) list.Start = start;

        using (ctx.Open(list))
        {
            ctx.ReadChildren(element);
        }

        ctx.Emit(list);
    }
}
