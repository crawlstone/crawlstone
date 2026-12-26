using Crawlstone.Engine.Scrape;

namespace Crawlstone.Engine.Jobs.Requests;

// What crawls and batches may ask for alike
internal interface IJobRequest
{
    int? Concurrency { get; }

    ScrapeOptions Scrape { get; }

    JobWebhook? Webhook { get; }
}
