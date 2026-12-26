using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Jobs;

/// <summary>
/// Writes the <c>data</c> of a Firecrawl job's webhook as Firecrawl's clients expect it.
/// </summary>
public interface IWebhookDocuments
{
    /// <summary>
    /// The document of a page.
    /// </summary>
    /// <param name="page">The page as the native API shows it.</param>
    /// <param name="result">What was scraped, <c>null</c> for a page that failed.</param>
    object Of(JobPageResult page, ScrapeResult? result);
}
