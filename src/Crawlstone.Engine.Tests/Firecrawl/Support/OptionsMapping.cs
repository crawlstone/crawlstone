using System.Text.Json;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Fetch.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Support;

// Firecrawl's options as a client sends them, mapped without a host
internal sealed class OptionsMapping
{
    public Uri Site { get; } = new("https://shop.example/a");

    public TestProxies Proxies { get; } = new();

    public async Task<ScrapeOptions> OptionsOfAsync(string json, CancellationToken cancellationToken)
    {
        var mapped = await MapAsync(json, cancellationToken);
        return mapped.Options;
    }

    public async Task<IReadOnlyList<string>> WarningsOfAsync(string json, CancellationToken cancellationToken)
    {
        var mapped = await MapAsync(json, cancellationToken);
        return mapped.Warnings;
    }

    // Null when the options were taken
    public async Task<CrawlstoneError?> RefusalOfAsync(string json, CancellationToken cancellationToken)
    {
        try
        {
            await MapAsync(json, cancellationToken);
            return null;
        }
        catch (CrawlstoneException refusal)
        {
            return refusal.Error;
        }
    }

    private Task<MappedOptions> MapAsync(string json, CancellationToken cancellationToken)
    {
        var body = JsonDocument.Parse(json).RootElement;
        var sent = CompatJson.Read<CompatScrapeRequest>(body, path: "");
        var mapper = new CompatOptionsMapper(new CompatProxies(Proxies));

        return mapper.MapAsync(sent, Site, cancellationToken);
    }
}
