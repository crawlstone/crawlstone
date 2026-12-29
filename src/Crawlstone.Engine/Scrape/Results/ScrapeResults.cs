using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Content.Metadata;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Requests;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Runs;

namespace Crawlstone.Engine.Scrape.Results;

// From a page and its content to what the caller and the request log get
internal static class ScrapeResults
{
    public static ScrapeResult Of(ScrapeRun run, ObtainedPage obtained, PageContent content, TimeSpan duration)
    {
        var (page, formats) = (obtained.Outcome.Page, run.Request.Formats);
        var fetch = new FetchInfo(
            Rung: obtained.Outcome.Rung,
            Cache: obtained.Cache,
            CachedAt: obtained.CachedAt,
            Duration: duration,
            Attempts: obtained.Outcome.Attempts
        );

        return new ScrapeResult
        {
            Id = run.Entry.Id,
            Url = run.Request.Url,
            FinalUrl = page.FinalUrl,
            StatusCode = page.StatusCode,
            ContentType = page.ContentType,
            Etag = EtagOf(page),
            Markdown = formats.OfType<MarkdownFormat>().Any() ? content.Markdown : null,
            Html = content.Html,
            RawHtml = content.RawHtml,
            Links = formats.OfType<LinksFormat>().Any() ? content.Links : null,
            Images = formats.OfType<ImagesFormat>().Any() ? content.Images : null,
            Metadata = content.Metadata,
            DiscoveredLinks = content.DiscoveredLinks,
            Fetch = fetch,
            Warnings =
            [
                .. obtained.Outcome.Warnings,
                .. content.Warnings,
                .. MissingText.WarningsOf(run.Request, obtained, content)
            ]
        };
    }

    private static string? EtagOf(FetchedPage page) =>
        MetadataText.Clean(page.Headers
            .FirstOrDefault(header => header.Key.Equals("ETag", StringComparison.OrdinalIgnoreCase))
            .Value);

    public static MarkdownOptions MarkdownOptionsOf(IReadOnlyList<FormatRequest> formats)
    {
        if (formats.OfType<MarkdownFormat>().FirstOrDefault() is not { } markdown) return new MarkdownOptions();

        return new MarkdownOptions
        {
            IncludeLinks = markdown.IncludeLinks,
            IncludeImages = markdown.IncludeImages
        };
    }

    public static ContentNeeds NeedsOf(IReadOnlyList<FormatRequest> formats) =>
        formats.Aggregate(ContentNeeds.Nothing, (needs, format) => needs | NeedOf(format));

    public static RequestFetch LoggedFetchOf(ObtainedPage obtained)
    {
        var (outcome, cache) = (obtained.Outcome, obtained.Cache.ToString().ToLowerInvariant());

        return new RequestFetch(outcome.Page.StatusCode, outcome.Rung, cache, outcome.Attempts);
    }

    private static ContentNeeds NeedOf(FormatRequest format) =>
        format switch
        {
            // A model reads the page as markdown
            MarkdownFormat or JsonFormat or SummaryFormat => ContentNeeds.Markdown,
            HtmlFormat => ContentNeeds.Html,
            RawHtmlFormat => ContentNeeds.RawHtml,
            LinksFormat => ContentNeeds.Links,
            ImagesFormat => ContentNeeds.Images,
            _ => ContentNeeds.Nothing
        };
}
