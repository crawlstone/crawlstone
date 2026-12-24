using System.Text.Json;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>The body of POST `/v2/batch/scrape`, with the options of a scrape at its top.</summary>
internal sealed record CompatBatchRequest : CompatScrapeOptions
{
    public IReadOnlyList<string>? Urls { get; init; }

    public bool? IgnoreInvalidURLs { get; init; }

    public int? MaxConcurrency { get; init; }

    // The batch that gets the URLs instead of a new one
    public string? AppendToId { get; init; }

    // An address or an object
    public JsonElement? Webhook { get; init; }
}
