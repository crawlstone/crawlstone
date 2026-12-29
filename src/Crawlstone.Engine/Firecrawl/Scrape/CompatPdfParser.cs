using Crawlstone.Engine.Content.Options;

namespace Crawlstone.Engine.Firecrawl.Scrape;

// Firecrawl's options of the parser `pdf`; those Crawlstone doesn't have get a warning
internal sealed record CompatPdfParser
{
    public int? MaxPages { get; init; }

    public bool? Pages { get; init; }

    // An older name of `pages`
    public bool? PageMarkdown { get; init; }

    public bool? PageMarkers { get; init; }

    public DocumentOptions Options =>
        new()
        {
            MaxPages = MaxPages,
            Pages = Pages ?? PageMarkdown ?? false,
            PageMarkers = PageMarkers ?? false
        };
}
