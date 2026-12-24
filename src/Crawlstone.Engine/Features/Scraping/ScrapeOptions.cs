using System.Text.Json.Serialization;
using Crawlstone.Engine.Features.Content;
using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>A scrape request without its URL, for search, crawl and batch; a new one holds the defaults.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record ScrapeOptions
{
    public IReadOnlyList<FormatRequest> Formats { get; init; } = [new MarkdownFormat()];

    public ContentOptions Content { get; init; } = new();

    public BrowserOptions Browser { get; init; } = new();

    public RequestOptions Request { get; init; } = new();

    public CacheOptions Cache { get; init; } = new();

    public DocumentOptions Documents { get; init; } = new();

    public ScrapeRequest For(Uri url) =>
        new()
        {
            Url = url,
            Formats = Formats,
            Content = Content,
            Browser = Browser,
            Request = Request,
            Cache = Cache,
            Documents = Documents
        };
}
