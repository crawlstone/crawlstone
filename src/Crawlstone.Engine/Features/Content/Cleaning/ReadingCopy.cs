using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// A copy of a page without its scripts and frames.
/// </summary>
public sealed class ReadingCopy
{
    // As deep as a page is parsed: parts put into each other would go deeper, and converters recurse
    private const int MaxLevels = 512;

    // AngleSharp goes through all scripts and frames of a document whenever a node leaves it
    private static readonly string[] Unread =
        ["script", "style", "template", "iframe", "frame", "object", "embed", "canvas", "base"];

    private readonly IHtmlDocument _copy;

    private readonly Embeds _embeds;

    private readonly Formulas _formulas;

    private readonly StreamedParts _streamed;

    private readonly Stack<(INode Source, INode Parent, int Level)> _pending = [];

    private ReadingCopy(IDocument page, CancellationToken cancellationToken)
    {
        var elements = page.Elements(cancellationToken);
        _embeds = new Embeds(elements);
        _formulas = new Formulas(elements);
        _streamed = new StreamedParts(elements);
        _copy = HtmlDom.Parse("", cancellationToken);
        _copy.RemoveChild(_copy.DocumentElement);
    }

    public static IHtmlDocument Of(IDocument page, CancellationToken cancellationToken)
    {
        var copy = new ReadingCopy(page, cancellationToken);
        copy._pending.Push((page.DocumentElement, copy._copy, 0));

        copy.AddPending(cancellationToken);

        foreach (var part in copy._streamed.TakeLeft())
        {
            copy.AddChildren(part, copy._copy.Body ?? (INode)copy._copy, level: 2);
            copy.AddPending(cancellationToken);
        }

        return copy._copy;
    }

    private void AddPending(CancellationToken cancellationToken)
    {
        while (_pending.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();
            Add(next.Source, next.Parent, next.Level);
        }
    }

    private void Add(INode source, INode parent, int level)
    {
        if (source is IText) parent.AppendChild(_copy.Import(source, deep: false));
        if (source is not IElement element) return;

        if (_streamed.Skips(element)) return;

        if (_streamed.PartFor(element) is { } part)
            AddChildren(part, parent, level);
        else if (_formulas.TextOf(element) is { } formula)
            parent.AppendChild(SpanOf(formula));
        else if (element.LocalName == "svg")
            parent.AppendChild(_copy.CreateTextNode(_embeds.TitleOf(element)));
        else if (_embeds.AddressOf(element) is { } address)
            parent.AppendChild(LinkTo(address, element.GetAttribute("title")));
        else if (element.LocalName is "video" or "audio")
            AddChildren(element, parent, level);
        else if (Unread.Contains(element.LocalName))
            return;
        else if (level >= MaxLevels && element.HasChildNodes)
            AddChildren(element, parent, level);
        else
            AddChildren(element, parent.AppendChild(CopyOf(element)), level + 1);
    }

    // Last first, so they are added in the order of the page
    private void AddChildren(IElement element, INode parent, int level)
    {
        if (_streamed.AnyWaits)
        {
            foreach (var child in _streamed.ChildrenOf(element).Reverse())
            {
                _pending.Push((child, parent, level));
            }

            return;
        }

        for (var index = element.ChildNodes.Length - 1; index >= 0; index--)
        {
            _pending.Push((element.ChildNodes[index], parent, level));
        }
    }

    // The class marks what the cleaning made a formula, so the page's own elements lose it
    private INode CopyOf(IElement element)
    {
        var copy = (IElement)_copy.Import(element, deep: false);
        if (Formulas.IsFormula(copy)) copy.RemoveAttribute("class");

        return copy;
    }

    // Its name keeps Markdown's signs in it as they are
    private IElement SpanOf(string formula)
    {
        var span = _copy.CreateElement("span");
        span.ClassName = Formulas.ClassName;
        span.TextContent = formula;
        return span;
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
