namespace Crawlstone.Engine.Features.Scraping.Caching;

/// <summary>One fetch and everyone who waits for it; it is stopped when the last of them has left.</summary>
internal sealed class PageFlight
{
    private readonly CancellationTokenSource _abandoned = new();

    private int _waiting;

    public CancellationToken Token => _abandoned.Token;

    public Task<ObtainedPage> Page { get; private set; } = null!;

    /// <summary>Ends once the page is in the cache too, never failing.</summary>
    public Task Settled { get; private set; } = null!;

    // Whether one of its callers lets the page be stored
    public bool IsStored { get; private set; }

    // Nobody new gets a failure or a lack of time that isn't theirs
    public bool CanBeJoined => !Page.IsCompleted || Page is { IsCompletedSuccessfully: true, Result.IsCutShort: false };

    public void Start(Task<ObtainedPage> page, Task settled) => (Page, Settled) = (page, settled);

    // Both only under the lock of the flights
    public void Join(bool isStored)
    {
        _waiting++;
        IsStored |= isStored;
    }

    public bool Leave() => --_waiting == 0;

    public void Abandon() => _abandoned.Cancel();
}
