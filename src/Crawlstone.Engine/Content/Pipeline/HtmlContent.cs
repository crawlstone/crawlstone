using AngleSharp.Dom;
using Crawlstone.Engine.Content.Cleanup;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.MainContent;
using Crawlstone.Engine.Content.Markdown;
using Crawlstone.Engine.Content.Metadata;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Requests;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Content.Pipeline;

/// <summary>
/// The HTML pipeline, which runs on one thread and is stopped by its token.
/// </summary>
public static class HtmlContent
{
    private const ContentNeeds OfCleanedPage =
        ContentNeeds.Markdown | ContentNeeds.Html | ContentNeeds.Links | ContentNeeds.Images
        | ContentNeeds.Emails | ContentNeeds.PhoneNumbers;

    public static PageContent Read(FetchedPage page, string html, ContentRequest request, PageBudget budget)
    {
        var cancellationToken = budget.Token;
        var document = HtmlDom.Parse(html, budget);

        // As the page has them, before any address becomes absolute
        var attributes = request.Needs.HasFlag(ContentNeeds.Attributes)
            ? AttributeReader.Read(document, request.Options.Attributes, budget)
            : [];

        var baseUrl = UrlResolver.BaseOf(document, page.FinalUrl);
        UrlResolver.Absolutize(document, baseUrl, budget);

        var content = new PageContent(
            Markdown: null,
            Html: null,
            RawHtml: request.Needs.HasFlag(ContentNeeds.RawHtml) ? html : null,
            Links: [],
            Images: [],
            Metadata: MetadataReader.Read(document, page.Headers),
            DiscoveredLinks: LinkReader.Discovered(document, cancellationToken),
            Warnings: [])
        {
            Attributes = attributes
        };

        if ((request.Needs & OfCleanedPage) == 0 || document.Body is null) return content;

        var rules = new CleaningRules(page.IsRendered, request.Options.RemoveBase64Images);
        var cleaned = PageCleaner.Clean(document, rules, cancellationToken);
        var isSelected = TrySelect(cleaned.Body!, request.Options, budget);
        if (!isSelected && request.Options.MainOnly)
            MainContentExtractor.Extract(cleaned, content.Metadata.Title, cancellationToken);

        return Write(cleaned.Body!, content, request.Needs, budget);
    }

    /// <summary>
    /// Whether the caller's selectors say what of the page is kept.
    /// </summary>
    public static bool TrySelect(IElement body, ContentOptions options, PageBudget budget)
    {
        SelectorFilter.Exclude(body, options.Exclude, budget.Token);
        if (options.Include.Count == 0) return false;

        var isFound = SelectorFilter.Include(body, options.Include, budget.Token);
        if (!isFound) budget.Warn("No element matches the include selectors.");
        return true;
    }

    /// <summary>
    /// The parts that were asked for, of what is left of the page.
    /// </summary>
    public static PageContent Write(IElement body, PageContent content, ContentNeeds needs, PageBudget budget) =>
        content with
        {
            Links = needs.HasFlag(ContentNeeds.Links) ? LinkReader.Links(body, budget) : [],
            Images = needs.HasFlag(ContentNeeds.Images) ? LinkReader.Images(body, budget) : [],
            Emails = needs.HasFlag(ContentNeeds.Emails) ? ContactReader.Emails(body, budget) : [],
            PhoneNumbers = needs.HasFlag(ContentNeeds.PhoneNumbers) ? ContactReader.PhoneNumbers(body, budget) : [],
            Markdown = needs.HasFlag(ContentNeeds.Markdown) ? MarkdownWriter.Write(body, budget) : null,
            Html = needs.HasFlag(ContentNeeds.Html) ? HtmlOf(body, budget) : null
        };

    // Comes last, since it takes attributes from the body that the other parts read
    private static string? HtmlOf(IElement body, PageBudget budget)
    {
        AttributeFilter.Apply(body, budget.Token);

        return budget
            .Written("HTML", body.WriteInnerHtml)
            ?.Trim();
    }
}
