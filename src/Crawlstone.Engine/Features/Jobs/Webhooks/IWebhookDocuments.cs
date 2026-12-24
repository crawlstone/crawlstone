using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>What Firecrawl's clients expect of a page, for the `data` of a compat job's webhook.</summary>
public interface IWebhookDocuments
{
    /// <summary>A page that failed has no `result`.</summary>
    object Of(JobPageResult page, ScrapeResult? result);
}
