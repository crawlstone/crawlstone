namespace Crawlstone.Engine.Features.Fetching.Browsing;

// Keeps actions on the site the caller named and the one their action led to; a page that leaves by itself gets none
internal sealed class ActionBounds(PageWay way)
{
    // What a caller can do about an action that didn't run
    public const string Advice =
        "Actions run on the site of the requested address, and where a click, a key or a script of theirs leads "
        + "directly. For any other site, request its address.";

    private volatile bool _hasActed;

    private volatile bool _isDone;

    private volatile bool _mayHaveLed;

    public bool HasStrayed => !way.IsAtHome;

    // Whether the action may have reached the page, so nobody can say that it didn't run
    public bool HasActed => _hasActed;

    // Whether an action reached the page and another can follow: a later move of the page may still be the caller's way
    public bool MayHaveLed => _mayHaveLed;

    // Whether nothing of the action is left but to wait for what the page makes of it
    public bool IsDone => _isDone;

    // The next action begins, and what the page loads from now on isn't the former one's doing
    public void Begin()
    {
        way.Forget();
        _hasActed = false;
        _isDone = false;
    }

    public void Finish() => _isDone = true;

    // No action is left, so whatever the page still does is its own affair
    public void End() => _mayHaveLed = false;

    // Ask right before an action reaches the page, behind every wait: the page may be new or the action given up
    public void Check(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (HasStrayed) throw new PageStrayedException();

        _hasActed = true;
        _mayHaveLed = true;
    }
}
