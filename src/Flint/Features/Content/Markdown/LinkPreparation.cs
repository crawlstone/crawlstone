using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// A link needs text on one line: a link around blocks links one of them, an empty one takes its label
public static class LinkPreparation
{
    private const string Blocks = "h1,h2,h3,h4,h5,h6,p,div,ul,ol,li,table,pre,figure,figcaption,section,article,header";

    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        foreach (var link in body.Elements(cancellationToken).Where(element => element.LocalName == "a"))
        {
            if (link.GetAttribute("href") is not { } href)
                link.Unwrap();
            else if (link.QuerySelector(Blocks) is not null)
                MoveInside(link, href);
            else if (IsEmpty(link))
                Label(link);
            else
                TextMarks.Strip(link, cancellationToken);
        }
    }

    private static void MoveInside(IElement link, string href)
    {
        var target = link.QuerySelector("h1,h2,h3,h4,h5,h6")
            ?? link.QuerySelectorAll(Blocks).FirstOrDefault(IsLeafWithText)
            ?? link;

        if (target != link)
        {
            Wrap(target, href);
            link.Unwrap();
            return;
        }

        // Nothing inside can carry it, so the text of it all is the link
        link.TextContent = Spaced(link.TextContent);
    }

    private static bool IsLeafWithText(IElement block) =>
        block.QuerySelector(Blocks) is null && !string.IsNullOrWhiteSpace(block.TextContent);

    private static void Wrap(IElement block, string href)
    {
        var inner = block.Owner!.CreateElement("a");
        inner.SetAttribute("href", href);

        while (block.FirstChild is { } child)
        {
            inner.AppendChild(child);
        }

        block.AppendChild(inner);
    }

    private static bool IsEmpty(IElement link) =>
        string.IsNullOrWhiteSpace(link.TextContent) && link.QuerySelector("img") is null;

    private static void Label(IElement link)
    {
        if (link.GetAttribute("aria-label") is { Length: > 0 } label)
            link.TextContent = label;
        else
            link.Remove();
    }

    private static string Spaced(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
