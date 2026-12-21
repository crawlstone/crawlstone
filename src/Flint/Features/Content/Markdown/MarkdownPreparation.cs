using AngleSharp.Dom;

namespace Flint.Features.Content.Markdown;

// Rewrites what the converter would get wrong; works on a copy, the cleaned HTML stays as it is
public static class MarkdownPreparation
{
    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        DefinitionPreparation.Prepare(body, cancellationToken);
        TablePreparation.Prepare(body, cancellationToken);
        LinkPreparation.Prepare(body, cancellationToken);
        InlinePreparation.Prepare(body, cancellationToken);
        ListPreparation.Prepare(body, cancellationToken);
    }
}
