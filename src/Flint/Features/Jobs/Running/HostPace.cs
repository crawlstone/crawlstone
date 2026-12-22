using Flint.Features.Fetching;
using Flint.Features.Fetching.Politeness;
using Flint.Features.Scraping;
using Microsoft.Extensions.Options;

namespace Flint.Features.Jobs.Running;

/// <summary>
/// Where the pages of all jobs wait for a host that wants a long gap between two fetches. They wait here instead of at
/// the fetch, where the wait would count against their timeout and keep a worker.
/// </summary>
internal sealed class HostPace(SiteRobots robots, NetworkClock clock, IOptionsMonitor<FetchingOptions> options)
    : IDisposable
{
    // A window of pages can wait out a shorter one within their timeouts
    private static readonly TimeSpan ShortestGap = TimeSpan.FromSeconds(1);

    private readonly HostGate _gate = new(clock, options);

    public async Task WaitAsync(ScrapeRequest request, CancellationToken cancellationToken)
    {
        var gap = await FindGapAsync(request, cancellationToken);
        if (gap < ShortestGap) return;

        // Only the start counts: how many run at once is up to the fetch
        using var turn = await _gate.EnterAsync(request.Url.IdnHost, gap, cancellationToken);
    }

    private async Task<TimeSpan> FindGapAsync(ScrapeRequest request, CancellationToken cancellationToken)
    {
        var fetching = options.CurrentValue;
        var configured = TimeSpan.FromMilliseconds(fetching.HostDelayMs);
        if (!fetching.RespectRobots) return configured;

        var file = await robots.ReadAsync(request.Url, request.Request, cancellationToken);

        return file.CrawlDelay > configured
            ? file.CrawlDelay
            : configured;
    }

    public void Dispose() => _gate.Dispose();
}
