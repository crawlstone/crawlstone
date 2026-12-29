using System.Text.Json;
using System.Text.Json.Serialization;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Scrape.Files;

namespace Crawlstone.Engine.Scrape.Results;

/// <summary>
/// A scraped page.
/// A format that was not asked for is <c>null</c>.
/// </summary>
public sealed record ScrapeResult
{
    /// <summary>
    /// Unique identifier of the scrape, the same as that of its entry in the request log.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// The address asked for, with <c>https://</c> added if it had none, and without a fragment that is no route.
    /// </summary>
    public required Uri Url { get; init; }

    /// <summary>
    /// The address of the page after redirects.
    /// </summary>
    public required Uri FinalUrl { get; init; }

    /// <summary>
    /// The HTTP status the site answered with.
    /// </summary>
    public required int StatusCode { get; init; }

    /// <summary>
    /// The content type the site declared, <c>null</c> when it declared none.
    /// </summary>
    public string? ContentType { get; init; }

    /// <summary>
    /// The <c>ETag</c> header the site sent, <c>null</c> when it sent none.
    /// </summary>
    public string? Etag { get; init; }

    /// <summary>
    /// The kept content as markdown.
    /// </summary>
    public string? Markdown { get; init; }

    /// <summary>
    /// The kept content as cleaned HTML.
    /// </summary>
    public string? Html { get; init; }

    /// <summary>
    /// The whole HTML of the page, not cleaned.
    /// </summary>
    public string? RawHtml { get; init; }

    /// <summary>
    /// The bytes of the page as they came, in base64.
    /// Also there when a document was not to be read.
    /// </summary>
    public byte[]? RawBase64 { get; init; }

    /// <summary>
    /// The links in the kept content.
    /// </summary>
    public IReadOnlyList<PageLink>? Links { get; init; }

    /// <summary>
    /// The images in the kept content.
    /// </summary>
    public IReadOnlyList<PageImage>? Images { get; init; }

    /// <summary>
    /// The email addresses in the links and the text of the kept content, each once.
    /// </summary>
    public IReadOnlyList<string>? Emails { get; init; }

    /// <summary>
    /// The international phone numbers in the links and the text of the kept content, each once and in E.164.
    /// </summary>
    public IReadOnlyList<string>? PhoneNumbers { get; init; }

    /// <summary>
    /// The attributes that were asked for, of the whole page.
    /// </summary>
    public IReadOnlyList<PageAttribute>? Attributes { get; init; }

    /// <summary>
    /// The picture of the page.
    /// </summary>
    public BlobLink? Screenshot { get; init; }

    /// <summary>
    /// The data a language model read from the page.
    /// Also <c>null</c> when it could not, which a warning tells.
    /// </summary>
    public JsonElement? Json { get; init; }

    /// <summary>
    /// The summary a language model wrote.
    /// Also <c>null</c> when it could not, which a warning tells.
    /// </summary>
    public string? Summary { get; init; }

    /// <summary>
    /// The formats that are missing because the language model took too long.
    /// </summary>
    public IReadOnlyList<string> TimedOutFormats { get; init; } = [];

    /// <summary>
    /// The answer of a language model to the question about the page.
    /// Also <c>null</c> when it could not, which a warning tells.
    /// </summary>
    public string? Answer { get; init; }

    /// <summary>
    /// The passages of the page a language model found for the query, empty when none fits.
    /// Also <c>null</c> when it could not, which a warning tells.
    /// </summary>
    public string? Highlights { get; init; }

    /// <summary>
    /// The pages of a PDF, each by itself, <c>null</c> when the request didn't ask or the page is none.
    /// </summary>
    public IReadOnlyList<DocumentPage>? Pages { get; init; }

    /// <summary>
    /// What the actions produced, <c>null</c> when the request had none.
    /// </summary>
    public ActionOutputs? Actions { get; init; }

    /// <summary>
    /// What the page says about itself.
    /// </summary>
    public PageMetadata Metadata { get; init; } = new();

    /// <summary>
    /// The web pages the whole page links to, for the crawler; the API does not return it.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<Uri> DiscoveredLinks { get; init; } = [];

    /// <summary>
    /// How the page was got.
    /// </summary>
    public required FetchInfo Fetch { get; init; }

    /// <summary>
    /// What the caller should know about the result, a sentence each.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
