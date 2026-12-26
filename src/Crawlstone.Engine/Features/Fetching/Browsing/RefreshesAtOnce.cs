namespace Crawlstone.Engine.Features.Fetching.Browsing;

// Refreshes of 0 s run before anybody reads the page; a site may wait that way, so only a few follow each other
internal sealed class RefreshesAtOnce
{
    // How many of them Chrome may follow in a row
    public const int Most = 5;

    private int _count;

    // How many pages had come when Chrome was to follow the last one, or null
    public int? Last { get; private set; }

    // How many pages had come when one was too many, so that the page stayed, or null
    public int? Ended { get; private set; }

    // Counts the one of the page that is there; false when it is one too many
    public bool TryFollow(int arrivals)
    {
        Last = arrivals;
        if (_count == Most) Ended = arrivals;
        else _count++;

        return Ended != arrivals;
    }

    // Counts from the beginning, for a page an action of the caller led to
    public void Restart() => _count = 0;
}
