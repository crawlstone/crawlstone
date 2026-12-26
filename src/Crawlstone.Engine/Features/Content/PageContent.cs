namespace Crawlstone.Engine.Features.Content;

/// <summary>
/// What was made of a page; a part that was not asked for is <c>null</c> or empty.
/// </summary>
/// <param name="Markdown">The content as markdown.</param>
/// <param name="Html">The cleaned HTML.</param>
/// <param name="RawHtml">The HTML as it was fetched.</param>
/// <param name="Links">Links of the page.</param>
/// <param name="Images">Images of the page.</param>
/// <param name="Metadata">What the page says about itself.</param>
/// <param name="DiscoveredLinks">Web pages a crawl can go to from here, each once and without fragment.</param>
/// <param name="Warnings">Sentences for the caller about what was left out.</param>
public sealed record PageContent(
    string? Markdown,
    string? Html,
    string? RawHtml,
    IReadOnlyList<PageLink> Links,
    IReadOnlyList<PageImage> Images,
    PageMetadata Metadata,
    IReadOnlyList<Uri> DiscoveredLinks,
    IReadOnlyList<string> Warnings);
