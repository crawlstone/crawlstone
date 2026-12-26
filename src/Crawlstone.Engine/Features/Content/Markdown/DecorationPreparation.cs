using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Markdown;

/// <summary>
/// Removes images with an empty alt text that no title or caption says anything about.
/// </summary>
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

        // The converter would put the caption with its links into the image's text
        foreach (var element in elements.Where(element => element.LocalName is "figure" or "figcaption"))
        {
            element.Rename(element.LocalName == "figure" ? "div" : "p");
        }
    }

    private static bool IsUnnamed(IElement element) =>
        element.LocalName == "img"
        && element.GetAttribute("alt") is { } alt
        && string.IsNullOrWhiteSpace(alt)
        && string.IsNullOrWhiteSpace(element.GetAttribute("title"));
}
