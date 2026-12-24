namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// Keeps what the actions of a request type, click and run on the site the caller named and on the one an action of
/// theirs has led to. A page that goes elsewhere by itself takes nothing along.
/// </summary>
internal sealed class ActionBounds(PageWay way)
{
    /// <summary>What a caller can do about an action that didn't run.</summary>
    public const string Advice =
        "Actions run on the site of the requested address, and where a click, a key or a script of theirs leads "
        + "directly. For any other site, request its address.";

    private volatile bool _hasActed;

    private volatile bool _isDone;

    private volatile bool _mayHaveLed;

    public bool HasStrayed => !way.IsAtHome;

    /// <summary>Whether the action may have reached the page, so nobody can say that it didn't run.</summary>
    public bool HasActed => _hasActed;

    /// <summary>
    /// Whether an action has reached the page and another one can follow. Where the page goes then may be the way of
    /// the caller, also when it leaves a while later.
    /// </summary>
    public bool MayHaveLed => _mayHaveLed;

    /// <summary>Whether nothing of the action is left but to wait for what the page makes of it.</summary>
    public bool IsDone => _isDone;

    /// <summary>The next action begins, and what the page loads from now on isn't the former one's doing.</summary>
    public void Begin()
    {
        way.Forget();
        _hasActed = false;
        _isDone = false;
    }

    public void Finish() => _isDone = true;

    /// <summary>No action is left, so whatever the page still does is its own affair.</summary>
    public void End() => _mayHaveLed = false;

    /// <summary>
    /// Asked right before an action reaches the page, behind every wait: its element may have come with another page,
    /// or after the action was given up.
    /// </summary>
    public void Check(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (HasStrayed) throw new PageStrayedException();

        _hasActed = true;
        _mayHaveLed = true;
    }
}
