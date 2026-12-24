using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// The time a page has to settle and to fill. One that comes in place of another begins anew, however long the way to
/// it took.
/// </summary>
internal sealed class PageTime(PageActivity activity, PagePatience patience, TimeSpan longest, NetworkClock clock)
{
    // A page that keeps on going to the next one is taken where it is
    private const int MostMoves = 5;

    private IResponse? _page;

    private TimeSpan _limit;

    private long _start;

    private int _moves;

    public TimeSpan Left => _limit - clock.Since(_start);

    public void Begin()
    {
        _moves = 0;
        Restart();
    }

    /// <summary>Begins anew for another page that has come since; false while it is the same one.</summary>
    public bool TryRestart()
    {
        if (activity.Response == _page || _moves == MostMoves) return false;

        _moves++;
        Restart();
        return true;
    }

    private void Restart()
    {
        var ofCaller = patience.Longest;

        _start = clock.Now;
        _page = activity.Response;
        _limit = longest < ofCaller ? longest : ofCaller;
    }
}
