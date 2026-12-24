using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// Calls a page back that leaves by itself for an address that doesn't answer. Until the next page is there Chrome
/// answers no call to this one, whoever makes it: a script of Crawlstone's, a click, a picture. Where an action of the
/// caller may have led, the page is left alone, and the limit of the action tells.
/// </summary>
internal sealed class PageRecall(
    IPage page, PageWay way, ActionBounds bounds, PagePatience patience, ICDPSession session, NetworkClock clock)
{
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(100);

    // How many pages had come when it stopped the last one
    private volatile int _stopped = -1;

    // How many had come when the stop met the next page instead
    private volatile int _cutShort = -1;

    private volatile Task _rest = Task.CompletedTask;

    /// <summary>Whether the page that is there now was called back.</summary>
    public bool HasStopped => _stopped == way.Arrivals;

    /// <summary>Whether the page that is there now came just as the one before it was called back.</summary>
    public bool HasCutShort => _cutShort == way.Arrivals;

    /// <summary>Completes when no page is being called back, and so it is clear which one is there.</summary>
    public Task Rest => _rest;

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

            // Before the way is over, since whoever waits for that asks for the rest next
            var stopping = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _rest = stopping.Task;
            if (way.TryGiveUp(trip)) await StopAsync(arrivals);
            stopping.SetResult();
        }
    }

    private async Task StopAsync(int arrivals)
    {
        _stopped = arrivals;

        try
        {
            await session.SendAsync("Page.stopLoading");
        }
        catch (PlaywrightException)
        {
            // It is closed meanwhile
        }

        if (way.Arrivals != arrivals) _cutShort = way.Arrivals;
    }
}
