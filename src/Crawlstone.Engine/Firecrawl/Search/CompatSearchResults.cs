using System.Globalization;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Search.Results;

namespace Crawlstone.Engine.Firecrawl.Search;

// From a result of the searcher to Firecrawl's answer
internal sealed class CompatSearchResults(CompatDocuments documents)
{
    public CompatSearchResponse Of(Guid id, SearchResult result, MappedSearch search)
    {
        var sources = search.Request.Sources;
        var data = new CompatSearchData(
            sources.Contains(SearchSource.Web)
                ? [.. result.Web.Select(hit => WebOf(hit, search))]
                : null,
            sources.Contains(SearchSource.News)
                ? NewsOf(result.News, search)
                : null,
            sources.Contains(SearchSource.Images)
                ? [.. result.Images.Select(ImageOf)]
                : null);

        string[] warnings = [.. search.Warnings, .. result.Warnings];

        // Crawlstone has no credits, but clients add these up: one for the search and one for each page scraped
        var scraped = result.Web
            .Where(hit => hit.Page is not null)
            .Select(hit => hit.Url)
            .Concat(result.News.Where(hit => hit.Page is not null).Select(hit => hit.Url))
            .Distinct(StringComparer.Ordinal)
            .Count();

        return new CompatSearchResponse(
            Success: true,
            Id: id,
            Data: data,
            CreditsUsed: 1 + scraped,
            Warning: warnings is [] ? null : string.Join(" ", warnings));
    }

    private CompatWebHit WebOf(WebHit hit, MappedSearch search)
    {
        var found = new CompatWebHit
        {
            Url = hit.Url,
            Title = hit.Title,
            Position = hit.Position,
            Description = hit.Description,
            Category = CategoryOf(hit.Url, search)
        };

        return WithPage(found, hit.Url, hit.Page);
    }

    private CompatNewsHit[] NewsOf(IReadOnlyList<NewsHit> hits, MappedSearch search)
    {
        var ordered = search.SortsByDate
            ? [.. hits.OrderByDescending(hit => TimeOf(hit.Date))]
            : hits;

        return [.. ordered.Select((hit, index) => NewsOf(hit, index + 1, search))];
    }

    private CompatNewsHit NewsOf(NewsHit hit, int position, MappedSearch search)
    {
        var found = new CompatNewsHit
        {
            Url = hit.Url,
            Title = hit.Title,
            Position = position,
            Snippet = hit.Description,
            Date = hit.Date,
            ImageUrl = hit.ImageUrl,
            Category = CategoryOf(hit.Url, search)
        };

        return WithPage(found, hit.Url, hit.Page);
    }

    // A hit that could not be scraped stays as it was found, and the answer's warning tells why
    private THit WithPage<THit>(THit hit, string url, ScrapeResult? page) where THit : CompatPageHit
    {
        if (page is null) return hit;

        var document = documents.Of(page, url, []);
        return (THit)(hit with
        {
            Markdown = document.Markdown,
            Html = document.Html,
            RawHtml = document.RawHtml,
            RawBase64 = document.RawBase64,
            Summary = document.Summary,
            Answer = document.Answer,
            Highlights = document.Highlights,
            Links = document.Links,
            LinksWithText = document.LinksWithText,
            Images = document.Images,
            ImageDetails = document.ImageDetails,
            Emails = document.Emails,
            PhoneNumbers = document.PhoneNumbers,
            Attributes = document.Attributes,
            Pages = document.Pages,
            Screenshot = document.Screenshot,
            Json = document.Json,
            Metadata = document.Metadata,
            Warning = document.Warning
        });
    }

    // Hits without a date that reads as one go last, in the order they came
    private static DateTimeOffset TimeOf(string? date) =>
        DateTimeOffset.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time)
            ? time
            : DateTimeOffset.MinValue;

    private static CompatImageHit ImageOf(ImageHit hit) =>
        new(hit.Title, hit.ImageUrl, hit.ImageWidth, hit.ImageHeight, hit.Url, hit.Position);

    private static string? CategoryOf(string url, MappedSearch search) =>
        search.Categories
            .FirstOrDefault(category => category.Holds(new Uri(url)))
            ?.Name;
}
