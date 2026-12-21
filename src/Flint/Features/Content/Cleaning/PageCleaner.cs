using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// Takes out of a page what no reader sees, and normalizes what each converter would read differently
public static class PageCleaner
{
    public static void Clean(IDocument document, CleaningRules rules, CancellationToken cancellationToken)
    {
        if (document.Body is not { } body) return;

        Comments.Remove(document, cancellationToken);
        Formulas.Replace(body, cancellationToken);
        Embeds.Replace(body, cancellationToken);
        Noscripts.Resolve(body, rules.IsRendered, cancellationToken);
        RemoveUnread(body, cancellationToken);
        HiddenElements.Remove(body, cancellationToken);
        FormControls.Remove(body, cancellationToken);
        Permalinks.Remove(body, cancellationToken);
        CodeBlocks.Normalize(body, cancellationToken);
        Images.Resolve(body, rules.RemoveBase64Images, cancellationToken);
    }

    private static void RemoveUnread(IElement body, CancellationToken cancellationToken)
    {
        foreach (var element in body.Elements(cancellationToken))
        {
            if (element.LocalName is "script" or "style" or "template" or "iframe" or "object" or "embed" or "canvas")
                element.Remove();
        }
    }
}
