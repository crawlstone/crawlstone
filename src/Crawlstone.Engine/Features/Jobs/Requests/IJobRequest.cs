using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Jobs.Requests;

// What crawls and batches may ask for alike
internal interface IJobRequest
{
    int? Concurrency { get; }

    ScrapeOptions Scrape { get; }

    JobWebhook? Webhook { get; }
}
