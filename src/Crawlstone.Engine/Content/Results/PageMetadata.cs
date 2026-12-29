using System.Text.Json;

namespace Crawlstone.Engine.Content.Results;

/// <summary>
/// What a page says about itself; each value but the JSON-LD is trimmed and cut at 2,000 characters.
/// </summary>
public sealed record PageMetadata
{
    /// <summary>
    /// Title of the page or document.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Description of the page.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Language of the page.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Keywords meta tag.
    /// </summary>
    public string? Keywords { get; init; }

    /// <summary>
    /// Robots meta tag.
    /// </summary>
    public string? Robots { get; init; }

    /// <summary>
    /// Address the page names as its canonical one.
    /// </summary>
    public string? CanonicalUrl { get; init; }

    /// <summary>
    /// Author of the page or document.
    /// </summary>
    public string? Author { get; init; }

    /// <summary>
    /// Publication date as the page writes it.
    /// </summary>
    public string? PublishedAt { get; init; }

    /// <summary>
    /// Date of the last change, as the page or document gives it.
    /// </summary>
    public string? ModifiedAt { get; init; }

    /// <summary>
    /// Name of the site.
    /// </summary>
    public string? SiteName { get; init; }

    /// <summary>
    /// Address of the icon of the site.
    /// </summary>
    public string? Favicon { get; init; }

    /// <summary>
    /// Open Graph tags, keyed by the whole property such as <c>og:title</c>.
    /// </summary>
    public IReadOnlyDictionary<string, string> OpenGraph { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Twitter card tags, keyed by the whole name such as <c>twitter:card</c>.
    /// </summary>
    public IReadOnlyDictionary<string, string> Twitter { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Every other meta tag by its name in lower case; a repeated name holds each of its values.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Meta { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>
    /// JSON-LD objects of the page.
    /// </summary>
    public IReadOnlyList<JsonElement> JsonLd { get; init; } = [];

    /// <summary>
    /// The other locales the page names, <c>og:locale:alternate</c>.
    /// </summary>
    public IReadOnlyList<string> AlternateLocales { get; init; } = [];

    /// <summary>
    /// The other versions of the page that it links to in its head.
    /// </summary>
    public IReadOnlyList<AlternateLink> Alternates { get; init; } = [];

    /// <summary>
    /// The headings of the whole page in their order, at most 500.
    /// </summary>
    public IReadOnlyList<PageHeading> Headings { get; init; } = [];

    /// <summary>
    /// Number of pages, only of documents.
    /// </summary>
    public int? PageCount { get; init; }

    /// <summary>
    /// How many of the pages were read, only of PDFs.
    /// </summary>
    public int? PagesRead { get; init; }

    /// <summary>
    /// Creation date, only of documents.
    /// </summary>
    public string? CreatedAt { get; init; }
}
