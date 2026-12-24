using System.Globalization;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Features.Searching;

namespace Crawlstone.Features.Playground.Results;

/// <summary>A hit of any source as the page lists it.</summary>
internal sealed record SearchHit(string Title, string Url, string? Description, string? Note, ScrapeResult? Page)
{
    public static SearchHit Of(WebHit hit) =>
        new(TitleOf(hit.Title, hit.Url), hit.Url, hit.Description, null, hit.Page);

    public static SearchHit Of(NewsHit hit) =>
        new(TitleOf(hit.Title, hit.Url), hit.Url, hit.Description, hit.Date, hit.Page);

    public static SearchHit Of(ImageHit hit)
    {
        var size = hit is { ImageWidth: { } width, ImageHeight: { } height }
            ? string.Create(CultureInfo.CurrentCulture, $"{width} × {height} pixels")
            : null;

        return new SearchHit(TitleOf(hit.Title, hit.Url), hit.ImageUrl, $"On {hit.Url}", size, null);
    }

    private static string TitleOf(string title, string url) =>
        string.IsNullOrWhiteSpace(title)
            ? url
            : title;
}
