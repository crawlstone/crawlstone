using System.Text.Json.Serialization;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Formats;

namespace Crawlstone.Engine.Scrape.Requests;

/// <summary>
/// A scrape request without its URL, as search, crawl and batch take it.
/// A new one holds the defaults.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record ScrapeOptions
{
    /// <summary>
    /// What to return of the page, markdown alone by default.
    /// </summary>
    public IReadOnlyList<FormatRequest> Formats { get; init; } = [new MarkdownFormat()];

    /// <summary>
    /// What of the page is kept.
    /// </summary>
    public ContentOptions Content { get; init; } = new();

    /// <summary>
    /// How a browser loads the page, when one is used.
    /// </summary>
    public BrowserOptions Browser { get; init; } = new();

    /// <summary>
    /// How the page is requested.
    /// </summary>
    public RequestOptions Request { get; init; } = new();

    /// <summary>
    /// How the page cache is used.
    /// </summary>
    public CacheOptions Cache { get; init; } = new();

    /// <summary>
    /// Whether PDFs and office documents are parsed.
    /// </summary>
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
