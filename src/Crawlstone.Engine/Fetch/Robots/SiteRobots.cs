using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Marten;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Fetch.Robots;

// What the robots.txt of a site asks of a job, apart from which pages it closes
internal sealed class SiteRobots(
    RobotsPolicy robots, IEgressProxies proxies, IDocumentStore store, IOptionsMonitor<FetchingOptions> options)
{
    // The file; one that can't be read, or isn't known yet and needs a proxy, asks nothing
    public async Task<RobotsFile> ReadAsync(Uri url, RequestOptions request, CancellationToken cancellationToken)
    {
        // Asking directly would show the site the address the proxy is there to hide
        if (proxies.UseFor(request.Proxy) is ProxyUse.Always)
            return await FindKnownAsync(url, request, cancellationToken);

        var access = new RobotsAccess(Egress.Direct, request.SkipTlsVerification);

        return await robots.ReadAsync(url, access, cancellationToken);
    }

    // How far apart the site wants two requests, as far as the settings heed it
    public async Task<TimeSpan> FindDelayAsync(Uri url, RequestOptions request, CancellationToken cancellationToken)
    {
        if (!options.CurrentValue.RespectRobots) return TimeSpan.Zero;

        var file = await ReadAsync(url, request, cancellationToken);

        return file.CrawlDelay;
    }

    // The first page that passed the proxy left it behind
    private async Task<RobotsFile> FindKnownAsync(
        Uri url, RequestOptions request, CancellationToken cancellationToken)
    {
        var id = RobotsEntry.IdOf(url, request.SkipTlsVerification);
        await using var session = store.QuerySession();
        var known = await session.LoadAsync<RobotsEntry>(id, cancellationToken);

        return known is null
            ? RobotsFile.Empty
            : RobotsFile.Parse(known.Content, options.CurrentValue.RobotsAgent);
    }
}
