using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Markdown;

/// <summary>
/// Prepares definition lists and disclosures: the term in bold, its content as blocks below.
/// </summary>
public static class DefinitionPreparation
{
    private static readonly string[] Blocks =
        ["p", "div", "h1", "h2", "h3", "h4", "h5", "h6", "ul", "ol", "table", "pre"];

    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var blocks = Descendants.Of(elements.Where(element => Blocks.Contains(element.LocalName)));

        foreach (var element in elements)
        {
            switch (element.LocalName)
            {
                case "dt" or "summary":
                    Embolden(element, isLine: !blocks.AnyIn(element));
                    break;

                case "dl" or "dd" or "details":
                    element.Rename("div");
                    break;
            }
        }
    }

    private static void Embolden(IElement term, bool isLine)
    {
        var paragraph = term.Rename("p");
        if (!isLine) return;

        var strong = paragraph.Owner!.CreateElement("strong");
        paragraph.MoveChildrenTo(strong);
        paragraph.AppendChild(strong);
    }
}
