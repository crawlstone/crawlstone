using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;

namespace Flint.Features.Content.Dom;

// Also asked for the copies of `<b>` and the like that the parser opens again in each block, which no event tells of
public sealed class CountedElementFactory(PageBudget budget) : IElementFactory<Document, HtmlElement>
{
    private static readonly IElementFactory<Document, HtmlElement> Elements =
        BrowsingContext.New().GetService<IElementFactory<Document, HtmlElement>>()!;

    private IElement? _last;

    // What is made of the document later costs the page nothing
    private bool _isParsed;

    public HtmlElement Create(
        Document document, string localName, string? prefix = null, NodeFlags flags = NodeFlags.None)
    {
        var element = IsMedia(localName)
            ? new HtmlElement(document, localName, prefix, flags)
            : Elements.Create(document, localName, prefix, flags);
        if (!_isParsed) TakeNext(element);

        return element;
    }

    /// <summary>Counts an element of the parser's own making, such as `<meta>` or `<svg>`.</summary>
    public void Created(IElement element)
    {
        if (element != _last) budget.TakeNode();
    }

    public void Parsed() => (_isParsed, _last) = (true, null);

    // The element before this one has its attributes by now: one of thousands costs more than itself when copied
    private void TakeNext(HtmlElement element)
    {
        budget.TakeAttributes(_last?.Attributes.Length ?? 0);
        budget.TakeNode();
        _last = element;
    }

    // AngleSharp's own looks for its source among all its children, for each of them
    private static bool IsMedia(string localName) => localName is "video" or "audio";
}
