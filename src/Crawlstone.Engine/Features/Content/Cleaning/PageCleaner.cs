using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// Takes out of a page what no reader sees, and normalizes what each converter would read differently.
/// </summary>
public static class PageCleaner
{
    /// <summary>
    /// A cleaned copy; the page itself keeps what it held.
    /// </summary>
    public static IHtmlDocument Clean(IDocument page, CleaningRules rules, CancellationToken cancellationToken)
    {
        var document = ReadingCopy.Of(page, cancellationToken);
        if (document.Body is not { } body) return document;

        Noscripts.Resolve(body, rules.IsRendered, cancellationToken);
        HiddenElements.Remove(body, cancellationToken);
        FormControls.Remove(body, cancellationToken);
        Permalinks.Remove(body, cancellationToken);
        CodeBlocks.Normalize(body, cancellationToken);
        Images.Resolve(body, rules.RemoveBase64Images, cancellationToken);
        return document;
    }
}
