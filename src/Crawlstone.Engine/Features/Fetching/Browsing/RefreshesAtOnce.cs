namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// Counts the refreshes of 0 s, which Chrome follows before anybody can read the page. A page waits for its site that
/// way, so a few may follow each other, to whatever address; those behind them would come for ever.
/// </summary>
internal sealed class RefreshesAtOnce
{
    /// <summary>How many of them Chrome may follow in a row.</summary>
    public const int Most = 5;

    private int _count;

    /// <summary>How many pages had come when Chrome was to follow the last one, or null.</summary>
    public int? Last { get; private set; }

    /// <summary>How many pages had come when one was too many, so that the page stayed, or null.</summary>
    public int? Ended { get; private set; }

    /// <summary>Counts the one of the page that is there; false when it is one too many.</summary>
    public bool TryFollow(int arrivals)
    {
        Last = arrivals;
        if (_count == Most) Ended = arrivals;
        else _count++;

        return Ended != arrivals;
    }

    /// <summary>Counts from the beginning, for a page an action of the caller led to.</summary>
    public void Restart() => _count = 0;
}
