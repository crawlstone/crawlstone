using Flint.Features.Fetching;

namespace Flint.Features.Compat.Requests;

/// <summary>What Firecrawl's `proxy` means here.</summary>
internal sealed class CompatProxies(IEgressProxies proxies)
{
    private const string Field = "proxy";

    public async Task<ProxyUse> ChooseAsync(
        CompatScrapeOptions sent, Uri site, CancellationToken cancellationToken) =>
        sent.Proxy switch
        {
            null or "auto" => ProxyUse.Auto,
            "basic" => ProxyUse.Never,
            "enhanced" or "stealth" when await HasProxyAsync(sent, site, cancellationToken) => ProxyUse.Always,
            "enhanced" or "stealth" => ProxyUse.Auto,
            _ => throw CompatRefusals.Of(Field, "`proxy` must be `basic`, `enhanced` or `auto`.")
        };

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
