namespace Crawlstone.Engine.Firecrawl.Scrape;

/// <summary>
/// The answer to a scrape.
/// </summary>
/// <param name="Success">Always <c>true</c>, since a failure has another shape.</param>
/// <param name="Data">The scraped page.</param>
public sealed record CompatScrapeResponse(bool Success, CompatDocument Data);
