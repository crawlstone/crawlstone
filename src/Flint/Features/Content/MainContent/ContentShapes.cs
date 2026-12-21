using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.MainContent;

public static class ContentShapes
{
    public static ContentShape Of(IElement root, CancellationToken cancellationToken)
    {
        var elements = root.Elements(cancellationToken);

        return new ContentShape(
            Text: TextSizes.Of(root, cancellationToken)[root],
            Tables: elements.Count(element => element.LocalName == "table"),
            CodeBlocks: elements.Count(element => element.LocalName == "pre"),
            Lists: elements.Count(element => element.LocalName is "ul" or "ol" or "dl"));
    }
}
