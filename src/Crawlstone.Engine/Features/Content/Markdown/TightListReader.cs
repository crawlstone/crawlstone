using AngleSharp.Dom;
using ReverseMarkdown.Dom;
using ReverseMarkdown.Readers;

namespace Crawlstone.Engine.Features.Content.Markdown;

// A list with blank lines between its items reads as paragraphs, and the converter's own makes one of any with a `<p>`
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
