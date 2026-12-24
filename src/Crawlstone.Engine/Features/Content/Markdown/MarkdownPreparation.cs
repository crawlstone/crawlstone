using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Markdown;

// Rewrites what the converter would get wrong; works on a copy, the cleaned HTML stays as it is
public static class MarkdownPreparation
{
    public static void Prepare(IElement body, PageBudget budget)
    {
        var cancellationToken = budget.Token;
        DecorationPreparation.Prepare(body, cancellationToken);
        SpacingPreparation.Prepare(body, cancellationToken);
        DefinitionPreparation.Prepare(body, cancellationToken);
        TablePreparation.Prepare(body, budget);
        LinkPreparation.Prepare(body, cancellationToken);
        InlinePreparation.Prepare(body, cancellationToken);
        ListPreparation.Prepare(body, cancellationToken);
        LiteralText.Prepare(body, cancellationToken);
        DropClasses(body, cancellationToken);
    }

    // The converter takes a fence's language from a wrapper's class too; `code` alone says it here
    private static void DropClasses(IElement body, CancellationToken cancellationToken)
    {
        foreach (var element in body.Elements(cancellationToken).Where(element => element.LocalName != "code"))
        {
            element.RemoveAttribute("class");
        }
    }
}
