using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

// Time a page has to settle and fill; a page that replaces it begins anew, however long the way took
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

    // Begins anew for another page that has come since; false while it is the same one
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
