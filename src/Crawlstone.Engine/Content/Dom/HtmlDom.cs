using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Content.Dom;

/// <summary>
/// Parses a page without running scripts or loading anything.
/// </summary>
public static class HtmlDom
{
    // AngleSharp itself keeps a DOM within 512 levels (HtmlDomTests)
    private static readonly string TooDeep =
        $"The page nests more than {HtmlParserOptions.DefaultMaximumDepth} levels, what stands deeper may be missing.";

    public static IHtmlDocument Parse(string html, CancellationToken cancellationToken) =>
        Parse(html, new PageBudget(cancellationToken));

    public static IHtmlDocument Parse(string html, PageBudget budget)
    {
        var factory = new CountedElementFactory(budget, html.Length);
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
        var deepest = 0;
        var pending = new Stack<(INode Node, int Level)>();
        pending.Push((document, 0));

        while (pending.TryPop(out var next))
        {
            if (next.Node is IElement)
                deepest = Math.Max(deepest, next.Level);
            else
                budget.TakeNode();

            for (var index = next.Node.ChildNodes.Length - 1; index >= 0; index--)
            {
                pending.Push((next.Node.ChildNodes[index], next.Level + 1));
            }
        }

        // The parser puts what is deeper beside the deepest element, where a table has no cell for it
        if (deepest >= HtmlParserOptions.DefaultMaximumDepth) budget.Warn(TooDeep);
    }
}
