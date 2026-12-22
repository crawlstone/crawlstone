using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// Copied without scripts and frames, since AngleSharp goes through all of a document's whenever a node leaves it
public sealed class ReadingCopy
{
    private static readonly string[] Unread =
        ["script", "style", "template", "iframe", "frame", "object", "embed", "canvas", "base"];

    private readonly IHtmlDocument _copy;

    private readonly Embeds _embeds;

    private readonly Formulas _formulas;

    private readonly Stack<(INode Source, INode Parent)> _pending = [];

    private ReadingCopy(IDocument page, CancellationToken cancellationToken)
    {
        var elements = page.Elements(cancellationToken);
        _embeds = new Embeds(elements);
        _formulas = new Formulas(elements);
        _copy = HtmlDom.Parse("", cancellationToken);
        _copy.RemoveChild(_copy.DocumentElement);
    }

    public static IHtmlDocument Of(IDocument page, CancellationToken cancellationToken)
    {
        var copy = new ReadingCopy(page, cancellationToken);
        copy._pending.Push((page.DocumentElement, copy._copy));

        while (copy._pending.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();
            copy.Add(next.Source, next.Parent);
        }

        return copy._copy;
    }

    private void Add(INode source, INode parent)
    {
        if (source is IText) parent.AppendChild(_copy.Import(source, deep: false));
        if (source is not IElement element) return;

        if (_formulas.TextOf(element) is { } formula)
            parent.AppendChild(_copy.CreateTextNode(formula));
        else if (element.LocalName == "svg")
            parent.AppendChild(_copy.CreateTextNode(_embeds.TitleOf(element)));
        else if (_embeds.AddressOf(element) is { } address)
            parent.AppendChild(LinkTo(address, element.GetAttribute("title")));
        else if (element.LocalName is "video" or "audio")
            AddChildren(element, parent);
        else if (!Unread.Contains(element.LocalName))
            AddChildren(element, parent.AppendChild(_copy.Import(element, deep: false)));
    }

    // Last first, so they are added in the order of the page
    private void AddChildren(IElement element, INode parent)
    {
        for (var index = element.ChildNodes.Length - 1; index >= 0; index--)
        {
            _pending.Push((element.ChildNodes[index], parent));
        }
    }

    private IElement LinkTo(string address, string? title)
    {
        var link = _copy.CreateElement("a");
        link.SetAttribute("href", address);
        link.TextContent = title?.Trim() is { Length: > 0 } named ? named : address;

        var paragraph = _copy.CreateElement("p");
        paragraph.AppendChild(link);
        return paragraph;
    }
}
