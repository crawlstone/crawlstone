using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Firecrawl.Requests;

namespace Crawlstone.Engine.Firecrawl.Scrape;

// What Firecrawl's `proxy` means here
internal sealed class CompatProxies(IEgressProxies proxies)
{
    private const string Field = "proxy";

    // What was asked for, before it is known whether there is a proxy to serve it
    public static ProxyUse AskedFor(CompatScrapeOptions sent) =>
        sent.Proxy switch
        {
            null or "auto" or "enhanced" or "stealth" => ProxyUse.Auto,
            "basic" => ProxyUse.Never,
            _ => throw CompatRefusals.Of(Field, "`proxy` must be `basic`, `enhanced` or `auto`.")
        };

    public async Task<ProxyUse> ChooseAsync(
        CompatScrapeOptions sent, Uri site, CancellationToken cancellationToken) =>
        sent.Proxy is "enhanced" or "stealth" && await HasProxyAsync(sent, site, cancellationToken)
            ? ProxyUse.Always
            : AskedFor(sent);

    public static IEnumerable<string> WarningsOf(CompatScrapeOptions sent, ProxyUse chosen) =>
        sent.Proxy is "enhanced" or "stealth" && chosen is ProxyUse.Auto
            ? [$"There is no working proxy, so `{Field}: {sent.Proxy}` was treated as `auto`."]
            : [];

    private async Task<bool> HasProxyAsync(
        CompatScrapeOptions sent, Uri site, CancellationToken cancellationToken)
    {
        var request = new FetchRequest(
            Url: site,
            Needs: FetchNeeds.Plain,
            Headers: sent.Headers ?? new Dictionary<string, string>(),
            SkipTls: false,
            Proxy: ProxyUse.Always,
            Country: sent.Location?.Country,
            Languages: sent.Location?.Languages ?? [],
            Timeout: TimeSpan.Zero,
            Purpose: FetchPurpose.Page
        );

        return await proxies.PickAsync(request, [], cancellationToken) is not null;
    }
}
