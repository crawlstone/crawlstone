using AngleSharp.Dom;
using Flint.Features.Content.Dom;
using SmartReader;

namespace Flint.Features.Content.MainContent;

// SmartReader's article, read from a copy of the DOM: its static and image methods would fetch by themselves
public static class ReadableContent
{
    // It takes no token and its work grows faster than the page: 20,000 elements are a few seconds at most
    private const int MaxElements = 20_000;

    // It reads the text below every element again: characters times the elements around them, five seconds at most
    private const int MaxNestedText = 20_000_000;

    public static (IElement Body, bool IsReadable)? Of(
        IDocument document, Uri baseUrl, CancellationToken cancellationToken)
    {
        if (document.Elements(cancellationToken).Count > MaxElements) return null;
        if (NestedTextOf(document, cancellationToken) > MaxNestedText) return null;

        var copy = HtmlDom.Parse(document.DocumentElement.OuterHtml, cancellationToken);
        using var reader = new Reader(baseUrl.AbsoluteUri, copy);
        reader.KeepClasses = true;

        var article = reader.GetArticle();
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrEmpty(article.Content)) return null;

        var content = HtmlDom.Parse(article.Content, cancellationToken);
        return (content.Body!, article.IsReadable);
    }

    private static long NestedTextOf(IDocument document, CancellationToken cancellationToken) =>
        document
            .Nodes(cancellationToken)
            .OfType<IText>()
            .Sum(text => (long)text.Length * text.Ancestors().Count());
}
