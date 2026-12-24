using System.Text.Json.Serialization;
using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>A scrape of many addresses as one job.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BatchRequest
{
    // As sent, so an invalid one can be reported back
    public required IReadOnlyList<string> Urls { get; init; }

    public bool IgnoreInvalidUrls { get; init; }

    public int? Concurrency { get; init; }

    public ScrapeOptions Scrape { get; init; } = new();

    public JobWebhook? Webhook { get; init; }
}
