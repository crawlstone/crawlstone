using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Content.Dom;

// A factory, since it is also asked for the copies of `<b>` the parser opens again, which no event tells of
/// <summary>
/// Makes the elements of a page and counts each in its <see cref="PageBudget"/>.
/// </summary>
public sealed class CountedElementFactory(PageBudget budget, int pageLength) : IElementFactory<Document, HtmlElement>
{
    private static readonly IElementFactory<Document, HtmlElement> Elements =
        BrowsingContext.New().GetService<IElementFactory<Document, HtmlElement>>()!;

    // The elements whose tag stays open past the end of their block
    private static readonly HashSet<string> Formatting =
        ["a", "b", "big", "code", "em", "font", "i", "nobr", "s", "small", "strike", "strong", "tt", "u"];

    private IElement? _last;

    // The parser tells of an element that a tag of the page made, and of no copy
    private bool _isFromTag;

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

    /// <summary>
    /// Counts an element of the parser's own making, such as <c>&lt;meta&gt;</c> or <c>&lt;svg&gt;</c>.
    /// </summary>
    public void Created(IElement element)
    {
        if (element == _last)
        {
            _isFromTag = true;
            return;
        }

        budget.TakeNode();
        if (element.LocalName == "meta") budget.TakeSearch(pageLength);
    }

    public void Parsed() => (_isParsed, _last) = (true, null);

    // The element before this one has its attributes by now: one of thousands costs more than itself when copied
    private void TakeNext(HtmlElement element)
    {
        if (_last is { } last) TakeAttributesOf(last);
        budget.TakeNode(WeightOf(element.LocalName));
        (_last, _isFromTag) = (element, false);
    }

    private void TakeAttributesOf(IElement last)
    {
        var attributes = last.Attributes.Length;
        budget.TakeAttributes(attributes);
        if (!_isFromTag && Formatting.Contains(last.LocalName)) budget.TakeReopened(attributes);
    }

    // What each costs next to a paragraph: a video becomes a paragraph with a link, a code block is built anew
    private static int WeightOf(string localName) =>
        localName switch
        {
            "video" or "audio" or "iframe" => 4,
            "table" or "pre" => 3,
            "a" or "img" or "label" or "input" => 2,
            _ => 1
        };

    // AngleSharp's own looks for its source among all its children, for each of them
    private static bool IsMedia(string localName) => localName is "video" or "audio";
}
