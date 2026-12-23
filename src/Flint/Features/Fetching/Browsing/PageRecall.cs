using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Calls a page back that leaves by itself for an address that doesn't answer. Until the next page is there Chrome
/// answers no call to this one, whoever makes it: a script of Flint's, a click, a picture. Where an action of the
/// caller may have led, the page is left alone, and the limit of the action tells.
/// </summary>
internal sealed class PageRecall(
    IPage page, PageWay way, ActionBounds bounds, PagePatience patience, ICDPSession session, NetworkClock clock)
{
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(100);

    // How many pages had come by the time it stopped the last one
    private volatile int _arrivals = -1;

    /// <summary>Whether the page that is there now was called back.</summary>
    public bool HasStopped => _arrivals == way.Arrivals;

    /// <summary>Looks after the page until it is read.</summary>
    public async Task WatchAsync(CancellationToken cancellationToken)
    {
        var arrivals = 0;
        var away = TimeSpan.Zero;

        // Of a tab that crashed nothing else may tell
        while (!page.IsClosed)
        {
            var start = clock.Now;
            await Task.Delay(Pause, clock.Provider, cancellationToken);
            if (arrivals != way.Arrivals) away = TimeSpan.Zero;
            arrivals = way.Arrivals;
            if (way.Departure is not { } trip) continue;

            // In all, since a script can send the page off again and again
            away += clock.Since(start);
            if (bounds.MayHaveLed || !patience.HasEnded(away)) continue;
            if (way.TryGiveUp(trip)) await StopAsync();
        }
    }

    private async Task StopAsync()
    {
        _arrivals = way.Arrivals;

        try
        {
            await session.SendAsync("Page.stopLoading");
        }
        catch (PlaywrightException)
        {
            // It is closed meanwhile
        }

        // Once more, since the stop may have met the next page in the moment it came
        _arrivals = way.Arrivals;
    }
}
