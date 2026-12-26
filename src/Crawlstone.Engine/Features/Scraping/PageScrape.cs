namespace Crawlstone.Engine.Features.Scraping;

/// <summary>
/// A page as an action read it.
/// </summary>
/// <param name="Url">The address the page had then.</param>
/// <param name="Html">The HTML of the page then.</param>
public sealed record PageScrape(Uri Url, string Html);
