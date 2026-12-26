using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Markdown;

/// <summary>
/// Prepares inline text: plain text for what Markdown has no sign for, headings on one line.
/// </summary>
public static class InlinePreparation
{
    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var sizes = TextSizes.Of(body, cancellationToken);
        var boxes = Descendants.Of(elements.Where(IsCheckbox));
        var blocks = Descendants.Of(elements.Where(IsBlock));
        var images = Descendants.Of(elements.Where(element => element.LocalName == "img"));
        JoinHeadingLines(elements);

        foreach (var element in elements)
        {
            if (element.Parent is null) continue;

            switch (element.LocalName)
            {
                // The converter sees a task box only when it stands in the item itself
                case "label" when boxes.AnyIn(element):
                    element.Unwrap();
                    break;

                case "sup" or "sub":
                    if (RaisedText.Of(element) is { } raised) element.TextContent = raised;
                    element.Unwrap();
                    break;

                // An editor's box around a whole article, which the converter would write on one line
                case "span" or "font" when blocks.AnyIn(element):
                    element.Unwrap();
                    break;

                case "kbd" or "mark":
                    element.Unwrap();
                    break;

                case "code" when element.ParentElement?.LocalName != "pre":
                    JoinLines(element);
                    break;

                case "h1" or "h2" or "h3" or "h4" or "h5" or "h6" when sizes[element] == 0 && !images.AnyIn(element):
                    element.Remove();
                    break;

                case "strong" or "b" or "em" or "i":
                    MergeFollowing(element, cancellationToken);
                    break;
            }
        }
    }

    private static void JoinHeadingLines(PageElements elements)
    {
        var inHeadings = elements.Within("h1", "h2", "h3", "h4", "h5", "h6");

        foreach (var line in elements.Where(element => element.LocalName == "br" && inHeadings.Contains(element)))
        {
            line.Parent!.ReplaceChild(line.Owner!.CreateTextNode(" "), line);
        }
    }

    // Line breaks of the markup, which would end the code or stand in a table cell as `<br>`
    private static void JoinLines(IElement code)
    {
        if (!code.TextContent.Contains('\n')) return;

        if (code.Children.All(child => child.LocalName == "span"))
        {
            code.TextContent = SpacedText.Of(code.TextContent);
            return;
        }

        foreach (var text in code.Descendants().OfType<IText>().ToList())
        {
            text.Data = SpacedText.WithEdges(text.Data);
        }
    }

    private static bool IsBlock(IElement element) =>
        element.LocalName is "p" or "div" or "ul" or "ol" or "table" or "pre" or "blockquote" or "hr"
            or "h1" or "h2" or "h3" or "h4" or "h5" or "h6";

    private static bool IsCheckbox(IElement element) =>
        element.LocalName == "input" && element.GetAttribute("type") == "checkbox";

    private static void MergeFollowing(IElement emphasis, CancellationToken cancellationToken)
    {
        while (emphasis.NextSibling is IElement next && FamilyOf(next) == FamilyOf(emphasis))
        {
            cancellationToken.ThrowIfCancellationRequested();
            next.MoveChildrenTo(emphasis);
            next.Remove();
        }
    }

    private static string FamilyOf(IElement element) =>
        element.LocalName switch
        {
            "b" => "strong",
            "i" => "em",
            var name => name
        };
}
