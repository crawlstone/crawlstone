using AngleSharp.Dom;
using Flint.Features.Content.Cleaning;
using Flint.Features.Content.Dom;
using Flint.Features.Content.MainContent;
using Flint.Features.Content.Markdown;
using Flint.Features.Content.Reading;
using Flint.Features.Fetching;

namespace Flint.Features.Content;

// The HTML pipeline of docs/plan/30-content.md §2, run on one thread and stopped by its token
public static class HtmlContent
{
    private const ContentNeeds OfCleanedPage =
        ContentNeeds.Markdown | ContentNeeds.Html | ContentNeeds.Links | ContentNeeds.Images;

    public static PageContent Read(
        FetchedPage page, string html, ContentRequest request, CancellationToken cancellationToken)
    {
        var document = HtmlDom.Parse(html, cancellationToken);
        var baseUrl = UrlResolver.BaseOf(document, page.FinalUrl);
        UrlResolver.Absolutize(document, baseUrl, cancellationToken);

        var content = new PageContent(
            Markdown: null,
            Html: null,
            RawHtml: request.Needs.HasFlag(ContentNeeds.RawHtml) ? html : null,
            Links: [],
            Images: [],
            Metadata: MetadataReader.Read(document, page.Headers),
            DiscoveredLinks: LinkReader.Discovered(document, cancellationToken),
            Warnings: []);
        if ((request.Needs & OfCleanedPage) == 0 || document.Body is null) return content;

        var rules = new CleaningRules(page.IsRendered, request.Options.RemoveBase64Images);
        PageCleaner.Clean(document, rules, cancellationToken);
        var warnings = Select(document, baseUrl, content.Metadata.Title, request.Options, cancellationToken);

        return Write(document.Body, content, request, cancellationToken) with
        {
            Warnings = warnings
        };
    }

    // The caller's selectors, else the main content when that alone is wanted
    private static IReadOnlyList<string> Select(
        IDocument document, Uri baseUrl, string? title, ContentOptions options, CancellationToken cancellationToken)
    {
        SelectorFilter.Exclude(document.Body!, options.Exclude, cancellationToken);

        if (options.Include.Count > 0)
        {
            return SelectorFilter.Include(document.Body!, options.Include, cancellationToken)
                ? []
                : ["No element matches the include selectors."];
        }

        if (options.MainOnly) MainContentExtractor.Extract(document, baseUrl, title, cancellationToken);
        return [];
    }

    private static PageContent Write(
        IElement body, PageContent content, ContentRequest request, CancellationToken cancellationToken)
    {
        var needs = request.Needs;
        var cleaned = (IElement)body.Clone();
        if (needs.HasFlag(ContentNeeds.Html)) AttributeFilter.Apply(cleaned, cancellationToken);

        return content with
        {
            Markdown = needs.HasFlag(ContentNeeds.Markdown) ? MarkdownWriter.Write(body, cancellationToken) : null,
            Html = needs.HasFlag(ContentNeeds.Html) ? cleaned.InnerHtml.Trim() : null,
            Links = needs.HasFlag(ContentNeeds.Links) ? LinkReader.Links(body, cancellationToken) : [],
            Images = needs.HasFlag(ContentNeeds.Images) ? LinkReader.Images(body, cancellationToken) : []
        };
    }
}
