using Flint.Features.Fetching;
using Microsoft.Extensions.Options;

namespace Flint.Features.Jobs.Running;

/// <summary>
/// Where the pages of all jobs wait for a host that wants a long gap between two fetches, to be scraped there one after
/// the other. At the fetch the wait would count against their timeout and keep a worker, and a page that redirects asks
/// the host more than once. Each instance keeps the pace for itself, as the fetches do.
/// </summary>
internal sealed class HostPace(SiteRobots robots, NetworkClock clock, IOptionsMonitor<FetchingOptions> options)
{
    // As many pages as there are workers can wait out a shorter one within their timeouts
    private static readonly TimeSpan ShortestGap = TimeSpan.FromSeconds(1);

    // Longer than any gap, or a host that was forgotten would be asked too early
    private static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(2);

    private readonly Lock _changing = new();

    private readonly Dictionary<string, HostTurn> _turns = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether the pages of the host are scraped one after the other.</summary>
    public async Task<bool> IsSlowAsync(Uri url, RequestOptions request, CancellationToken cancellationToken) =>
        await FindGapAsync(url, request, cancellationToken) >= ShortestGap;

    /// <summary>
    /// Waits for the turn at a slow host, and holds it until the result is disposed; null for any other host. Never
    /// wait here with a worker or another turn in hand.
    /// </summary>
    public async Task<IDisposable?> EnterAsync(Uri url, RequestOptions request, CancellationToken cancellationToken)
    {
        var gap = await FindGapAsync(url, request, cancellationToken);

        return gap >= ShortestGap
            ? await TurnAt(url).TakeAsync(gap, cancellationToken)
            : null;
    }

    private async Task<TimeSpan> FindGapAsync(Uri url, RequestOptions request, CancellationToken cancellationToken)
    {
        var fetching = options.CurrentValue;
        var configured = TimeSpan.FromMilliseconds(fetching.HostDelayMs);
        if (!fetching.RespectRobots) return configured;

        var file = await robots.ReadAsync(url, request, cancellationToken);

        return file.CrawlDelay > configured
            ? file.CrawlDelay
            : configured;
    }

    private HostTurn TurnAt(Uri url)
    {
        var host = HostOf(url);

        lock (_changing)
        {
            if (!_turns.TryGetValue(host, out var turn))
            {
                RemoveIdle();
                turn = new HostTurn(clock);
                _turns.Add(host, turn);
            }

            turn.Touch();
            return turn;
        }
    }

    // One of the two mostly leads to the other
    private static string HostOf(Uri url)
    {
        var host = url.IdnHost.TrimEnd('.');

        return host.StartsWith("www.", StringComparison.OrdinalIgnoreCase)
            ? host[4..]
            : host;
    }

    private void RemoveIdle()
    {
        var idle = _turns
            .Where(entry => entry.Value.HasIdled(IdleLimit))
            .Select(entry => entry.Key)
            .ToList();

        foreach (var host in idle)
        {
            _turns.Remove(host);
        }
    }
}
