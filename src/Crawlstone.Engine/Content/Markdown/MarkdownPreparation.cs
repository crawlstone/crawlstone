using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Content.Markdown;

/// <summary>
/// Rewrites in a copy of the page what the Markdown converter would get wrong.
/// </summary>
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
