using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

namespace Flint.Features.Content.Dom;

// Parses without scripting or loading anything; AngleSharp itself keeps a DOM within 512 levels (HtmlDomTests)
public static class HtmlDom
{
    public static IHtmlDocument Parse(string html, CancellationToken cancellationToken) =>
        Parse(html, new PageBudget(cancellationToken));

    public static IHtmlDocument Parse(string html, PageBudget budget)
    {
        var factory = new CountedElementFactory(budget);
        var options = new HtmlParserOptions
        {
            OnCreated = (element, _) => factory.Created(element)
        };

        var configuration = Configuration.Default.WithOnly<IElementFactory<Document, HtmlElement>>(factory);
        var document = new HtmlParser(options, BrowsingContext.New(configuration)).ParseDocument(html);
        factory.Parsed();
        TakeOthers(document, budget);
        return document;
    }

    // The parser tells of no text and no comment; it is through a body full of them in a few seconds
    private static void TakeOthers(IDocument document, PageBudget budget)
    {
        foreach (var _ in document.Nodes(budget.Token).Where(node => node is not IElement))
        {
            budget.TakeNode();
        }
    }
}
