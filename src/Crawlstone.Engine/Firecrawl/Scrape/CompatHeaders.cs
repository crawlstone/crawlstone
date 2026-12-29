using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Firecrawl.Scrape;

// Apps copy a browser's headers whole, also those of the connection, which is Crawlstone's own
internal static class CompatHeaders
{
    public static (CompatScrapeOptions Options, IReadOnlyList<string> Warnings) WithoutReserved(
        CompatScrapeOptions sent)
    {
        var reserved = sent.Headers?.Keys
            .Where(HeaderRules.IsReserved)
            .ToList();
        if (reserved is null or []) return (sent, []);

        var kept = sent.Headers!
            .Where(header => !reserved.Contains(header.Key))
            .ToDictionary();
        var options = sent with
        {
            Headers = kept
        };

        return (options, [.. reserved.Select(name => $"Crawlstone sets `{name}` itself and ignored yours.")]);
    }
}
