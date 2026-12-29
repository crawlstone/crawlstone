using AngleSharp.Dom;
using Crawlstone.Engine.Content.Cleanup;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Options;

namespace Crawlstone.Engine.Content.Markdown;

/// <summary>
/// Takes out of the markdown's copy of a page what the markdown alone is not to have.
/// </summary>
public static class MarkdownParts
{
    public static void Remove(IElement body, ContentOptions options, CancellationToken cancellationToken)
    {
        if (options.RemoveBase64Images) Images.RemoveBase64(body, cancellationToken);
        if (!options.Markdown.IncludeImages) RemoveImages(body, cancellationToken);
        if (!options.Markdown.IncludeLinks) UnwrapLinks(body, cancellationToken);
    }

    private static void RemoveImages(IElement body, CancellationToken cancellationToken)
    {
        foreach (var image in body.Elements(cancellationToken).Where(element => element.LocalName == "img"))
        {
            image.Remove();
        }
    }

    private static void UnwrapLinks(IElement body, CancellationToken cancellationToken)
    {
        foreach (var link in body.Elements(cancellationToken).Where(element => element.LocalName == "a"))
        {
            link.Unwrap();
        }
    }
}
