using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// A news article a search found.
/// </summary>
/// <param name="Position">The place of the hit among those of its source, from 1.</param>
/// <param name="Url">The address of the page.</param>
/// <param name="Title">The title of the page, empty when the provider told none.</param>
/// <param name="Description">The text the provider shows under the title, <c>null</c> when it told none.</param>
/// <param name="Date">
/// An ISO date where the provider's text reads as one in a single way, else that text; <c>null</c> for none.
/// </param>
/// <param name="ImageUrl">The address of the article's picture, <c>null</c> for none.</param>
/// <param name="Category">Always <c>null</c> here; only <c>/v2</c> tells a category, in a type of its own.</param>
/// <param name="Page">The scraped page, <c>null</c> without scraping, after a failure or when time ran out.</param>
public sealed record NewsHit(
    int Position,
    string Url,
    string Title,
    string? Description,
    string? Date,
    string? ImageUrl,
    string? Category = null,
    ScrapeResult? Page = null);
