using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Metadata;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Content.Requests;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Content.Documents;

/// <summary>
/// Makes the parts of a page from a parsed document, without cleaning anything away as clutter.
/// </summary>
public static class DocumentContent
{
    public static PageContent Read(
        FetchedPage page, ParsedDocument parsed, ContentRequest request, PageBudget budget)
    {
        foreach (var warning in parsed.Warnings)
        {
            budget.Warn(warning);
        }

        if (request.Needs.HasFlag(ContentNeeds.RawHtml)) budget.Warn("A document has no raw HTML.");

        var document = HtmlDom.Parse(parsed.Html, budget);
        UrlResolver.Absolutize(document, page.FinalUrl, budget);

        var content = new PageContent(
            Markdown: null,
            Html: null,
            RawHtml: null,
            Links: [],
            Images: [],
            Metadata: Cleaned(parsed.Metadata),
            DiscoveredLinks: LinkReader.Discovered(document, budget.Token),
            Warnings: []);

        HtmlContent.TrySelect(document.Body!, request.Options, budget);
        return HtmlContent.Write(document.Body!, content, request.Needs, budget);
    }

    private static PageMetadata Cleaned(PageMetadata metadata) =>
        metadata with
        {
            Title = MetadataText.Clean(metadata.Title),
            Author = MetadataText.Clean(metadata.Author),
            Description = MetadataText.Clean(metadata.Description),
            Keywords = MetadataText.Clean(metadata.Keywords),
            Language = MetadataText.Clean(metadata.Language)
        };
}
