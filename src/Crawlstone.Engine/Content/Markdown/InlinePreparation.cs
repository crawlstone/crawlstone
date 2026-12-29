using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;

namespace Crawlstone.Engine.Content.Markdown;

/// <summary>
/// Prepares inline text: plain text for what Markdown has no sign for, headings on one line.
/// </summary>
public static class InlinePreparation
{
    // Not what is struck out, or it would read as valid
    private static readonly string[] Emphasis = ["strong", "b", "em", "i", "cite"];

    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var sizes = TextSizes.Of(body, cancellationToken);
        var boxes = Descendants.Of(elements.Where(IsCheckbox));
        var blocks = Descendants.Of(elements.Where(IsBlock));
        var images = Descendants.Of(elements.Where(element => element.LocalName == "img"));
        var inHeadings = elements.Within("h1", "h2", "h3", "h4", "h5", "h6");
        JoinBrokenLines(elements);
        OpenAroundBlocks(elements, sizes);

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

                // The converter leaves a block out of a heading, and its code may stay
                case "pre" when inHeadings.Contains(element):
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

    // A heading, a link and code are one line
    private static void JoinBrokenLines(PageElements elements)
    {
        var inLines = elements.Within("h1", "h2", "h3", "h4", "h5", "h6", "a", "code");

        foreach (var line in elements.Where(element => element.LocalName == "br" && inLines.Contains(element)))
        {
            line.Parent!.ReplaceChild(line.Owner!.CreateTextNode(" "), line);
        }
    }

    // `<b><p>…</p><pre>…`, as Google Docs has around a text: the converter would write one line, without code
    private static void OpenAroundBlocks(PageElements elements, TextSizes sizes)
    {
        var structures = Descendants.Of(elements.Where(IsStructure));
        var blocks = Descendants.Of(elements.Where(IsBlock));
        var leaves = elements
            .Where(element => IsBlock(element) && !blocks.AnyIn(element) && sizes[element] > 0)
            .ToList();
        var first = Descendants.Of(leaves);
        var last = Descendants.Of(leaves.AsEnumerable().Reverse());

        foreach (var element in elements.Where(element => Emphasis.Contains(element.LocalName)))
        {
            if (structures.AnyIn(element) || first.FirstIn(element) != last.FirstIn(element)) element.Unwrap();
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

    // What Markdown can't write inside a line
    private static bool IsStructure(IElement element) => IsBlock(element) && element.LocalName is not ("p" or "div");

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
