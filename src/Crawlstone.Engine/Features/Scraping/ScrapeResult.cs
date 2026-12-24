using System.Text.Json;
using System.Text.Json.Serialization;
using Crawlstone.Engine.Features.Content;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>A scraped page; a format that was not asked for is null.</summary>
public sealed record ScrapeResult
{
    public required Guid Id { get; init; }

    public required Uri Url { get; init; }

    public required Uri FinalUrl { get; init; }

    public required int StatusCode { get; init; }

    public string? ContentType { get; init; }

    public string? Markdown { get; init; }

    public string? Html { get; init; }

    public string? RawHtml { get; init; }

    public IReadOnlyList<PageLink>? Links { get; init; }

    public IReadOnlyList<PageImage>? Images { get; init; }

    public BlobLink? Screenshot { get; init; }

    public JsonElement? Json { get; init; }

    public string? Summary { get; init; }

    public ActionOutputs? Actions { get; init; }

    public PageMetadata Metadata { get; init; } = new();

    // Every link of the whole page, for the crawler; no caller asked for them
    [JsonIgnore]
    public IReadOnlyList<Uri> DiscoveredLinks { get; init; } = [];

    public required FetchInfo Fetch { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
