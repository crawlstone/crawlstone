using Flint.Features.Activity;
using Flint.Features.Content;
using Flint.Features.Fetching;
using Flint.Features.Scraping.Caching;

namespace Flint.Features.Scraping;

// From a page and its content to what the caller and the request log get
internal static class ScrapeResults
{
    private const string BlockedWarning = "The site refused automated access.";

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
            Markdown = content.Markdown,
            Html = content.Html,
            RawHtml = content.RawHtml,
            Links = formats.OfType<LinksFormat>().Any() ? content.Links : null,
            Images = formats.OfType<ImagesFormat>().Any() ? content.Images : null,
            Metadata = content.Metadata,
            DiscoveredLinks = content.DiscoveredLinks,
            Fetch = fetch,
            Warnings = [.. BlocksOf(obtained), .. content.Warnings, .. ModelFormats.WarningsOf(formats)]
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
            MarkdownFormat => ContentNeeds.Markdown,
            HtmlFormat => ContentNeeds.Html,
            RawHtmlFormat => ContentNeeds.RawHtml,
            LinksFormat => ContentNeeds.Links,
            ImagesFormat => ContentNeeds.Images,
            _ => ContentNeeds.Nothing
        };

    private static IEnumerable<string> BlocksOf(ObtainedPage obtained) =>
        obtained.Outcome.Attempts is [.., { Outcome: AttemptOutcome.Blocked }]
            ? [BlockedWarning]
            : [];
}
