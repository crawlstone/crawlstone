namespace Crawlstone.Engine.Features.Content;

/// <summary>What was made of a page; a part that was not asked for is null or empty.</summary>
public sealed record PageContent(
    string? Markdown,
    string? Html,
    string? RawHtml,
    IReadOnlyList<PageLink> Links,
    IReadOnlyList<PageImage> Images,
    PageMetadata Metadata,
    IReadOnlyList<Uri> DiscoveredLinks,
    IReadOnlyList<string> Warnings);
