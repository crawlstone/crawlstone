using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;

namespace Crawlstone.Engine.Content.Markdown;

/// <summary>
/// Gives every link text on one line, as Markdown needs.
/// </summary>
public sealed class LinkPreparation
{
    private static readonly string[] Headings = ["h1", "h2", "h3", "h4", "h5", "h6"];

    private static readonly HashSet<string> Blocks =
    [
        .. Headings,
        "p", "div", "ul", "ol", "li", "table", "pre", "figure", "figcaption", "section", "article", "header"
    ];

    private readonly TextSizes _sizes;

    private readonly Descendants _images;

    private readonly Descendants _blocks;

    private readonly Descendants _headings;

    private readonly Descendants _codes;

    // The innermost blocks that hold text, code aside
    private readonly Descendants _leaves;

    private LinkPreparation(IElement body, PageElements elements, CancellationToken cancellationToken)
    {
        _sizes = TextSizes.Of(body, cancellationToken);
        _images = Descendants.Of(elements.Where(element => element.LocalName == "img"));
        _blocks = Descendants.Of(elements.Where(IsBlock));
        _headings = Descendants.Of(elements.Where(element => Headings.Contains(element.LocalName)));
        _codes = Descendants.Of(elements.Where(element => element.LocalName == "pre"));
        _leaves = Descendants.Of(elements.Where(element => IsBlock(element) && IsLeafWithText(element)));
    }

    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var preparation = new LinkPreparation(body, elements, cancellationToken);

        foreach (var link in elements.Where(element => element.LocalName == "a"))
        {
            preparation.PrepareLink(link, cancellationToken);
        }
    }

    private void PrepareLink(IElement link, CancellationToken cancellationToken)
    {
        if (link.GetAttribute("href") is not { } href)
            link.Unwrap();
        else if (_blocks.AnyIn(link))
            MoveInside(link, href, cancellationToken);
        else if (_sizes[link] == 0 && !_images.AnyIn(link))
            Label(link);
        else
            TextMarks.Strip(link, cancellationToken);
    }

    private void MoveInside(IElement link, string href, CancellationToken cancellationToken)
    {
        if ((_headings.FirstIn(link) ?? _leaves.FirstIn(link)) is { } target)
        {
            Wrap(target, href);
            link.Unwrap();
            return;
        }

        // No link can stand around a code block, nor inside one
        if (_codes.AnyIn(link))
        {
            link.Unwrap();
            return;
        }

        if (_images.AnyIn(link))
        {
            KeepImages(link, cancellationToken);
            return;
        }

        // Nothing inside can carry it, so the text of it all is the link
        link.TextContent = SpacedText.Of(link.TextContent);
    }

    // `<a><div><img></div></a>`, a picture of a product
    private static void KeepImages(IElement link, CancellationToken cancellationToken)
    {
        var images = link
            .Elements(cancellationToken)
            .Where(element => element.LocalName == "img")
            .ToList();
        var text = SpacedText.Of(link.TextContent);
        link.TextContent = "";

        foreach (var image in images)
        {
            link.AppendChild(image);
        }

        if (text.Length > 0) link.AppendChild(link.Owner!.CreateTextNode(" " + text));
    }

    private static bool IsBlock(IElement element) => Blocks.Contains(element.LocalName);

    private bool IsLeafWithText(IElement block) =>
        block.LocalName != "pre" && !_blocks.AnyIn(block) && _sizes[block] > 0;

    private static void Wrap(IElement block, string href)
    {
        var inner = block.Owner!.CreateElement("a");
        inner.SetAttribute("href", href);
        block.MoveChildrenTo(inner);
        block.AppendChild(inner);
    }

    private static void Label(IElement link)
    {
        if (link.GetAttribute("aria-label") is { Length: > 0 } label)
            link.TextContent = label;
        else
            link.Remove();
    }
}
