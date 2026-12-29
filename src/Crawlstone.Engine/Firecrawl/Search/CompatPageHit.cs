using System.Text.Json;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Firecrawl.Scrape;

namespace Crawlstone.Engine.Firecrawl.Search;

/// <summary>
/// A search hit that is a page.
/// When scraped, what <see cref="CompatDocument"/> holds stands next to its address.
/// </summary>
public abstract record CompatPageHit
{
    /// <summary>
    /// The address of the page.
    /// </summary>
    public required string Url { get; init; }

    /// <summary>
    /// The title of the page, empty when the provider told none.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// The place of the hit among those of its source, from 1.
    /// </summary>
    public required int Position { get; init; }

    /// <summary>
    /// The asked category the address belongs to, <c>null</c> for none.
    /// </summary>
    public string? Category { get; init; }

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
    /// </summary>
    public byte[]? RawBase64 { get; init; }

    /// <summary>
    /// The summary a language model wrote.
    /// </summary>
    public string? Summary { get; init; }

    /// <summary>
    /// The answer of a language model to the question about the page.
    /// </summary>
    public string? Answer { get; init; }

    /// <summary>
    /// The passages of the page a language model found for the query, empty when none fits.
    /// </summary>
    public string? Highlights { get; init; }

    /// <summary>
    /// The addresses of the links in the kept content.
    /// </summary>
    public IReadOnlyList<string>? Links { get; init; }

    /// <summary>
    /// The links in the kept content with their labels, when the format asked for them.
    /// </summary>
    public IReadOnlyList<CompatLink>? LinksWithText { get; init; }

    /// <summary>
    /// The addresses of the images in the kept content.
    /// </summary>
    public IReadOnlyList<string>? Images { get; init; }

    /// <summary>
    /// The images in the kept content with their alt texts, when the format asked for them.
    /// </summary>
    public IReadOnlyList<CompatImage>? ImageDetails { get; init; }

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
    /// The pages of a PDF, each by itself, when the parser was asked for them.
    /// </summary>
    public IReadOnlyList<DocumentPage>? Pages { get; init; }

    /// <summary>
    /// The address of the picture of the page.
    /// </summary>
    public string? Screenshot { get; init; }

    /// <summary>
    /// The data a language model read from the page.
    /// </summary>
    public JsonElement? Json { get; init; }

    /// <summary>
    /// What is known about the page and its meta tags, <c>null</c> when it was not scraped.
    /// </summary>
    public IReadOnlyDictionary<string, object>? Metadata { get; init; }

    /// <summary>
    /// What the caller should know about the page, <c>null</c> when nothing.
    /// </summary>
    public string? Warning { get; init; }
}
