using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// An image whose author left its text empty is decoration, unless a title or a caption says something about it
public static class DecorationPreparation
{
    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var captions = Descendants.Of(elements.Where(element => element.LocalName == "figcaption"));

        foreach (var image in elements.Where(IsUnnamed))
        {
            var hasCaption = image.Closest("figure") is { } figure && captions.AnyIn(figure);
            if (!hasCaption) image.Remove();
        }
    }

    private static bool IsUnnamed(IElement element) =>
        element.LocalName == "img"
        && element.GetAttribute("alt") is { } alt
        && string.IsNullOrWhiteSpace(alt)
        && string.IsNullOrWhiteSpace(element.GetAttribute("title"));
}
