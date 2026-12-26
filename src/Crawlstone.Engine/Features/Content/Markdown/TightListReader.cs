using AngleSharp.Dom;
using ReverseMarkdown.Dom;
using ReverseMarkdown.Readers;

namespace Crawlstone.Engine.Features.Content.Markdown;

/// <summary>
/// Reads a list for the converter without blank lines between its items.
/// </summary>
public sealed class TightListReader(bool isOrdered) : IMdReader
{
    // The converter's own reader makes paragraphs of any list with a `<p>`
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
