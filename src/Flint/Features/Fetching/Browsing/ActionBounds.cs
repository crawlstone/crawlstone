namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Keeps what the actions of a request type, click and run on the site the caller named, when the page leaves it by
/// itself. Once an action can have led elsewhere, the way from there is the caller's own.
/// </summary>
internal sealed class ActionBounds(PageVisit visit)
{
    private volatile bool _isLifted;

    public bool IsLifted => _isLifted;

    public bool HasStrayed => !_isLifted && !visit.IsAtHome;

    /// <summary>
    /// Asked right before an action reaches the page, behind every wait: its element may have come with another page,
    /// or after the action was given up.
    /// </summary>
    public void Check(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (HasStrayed) throw new PageStrayedException();
    }

    public void Lift() => _isLifted = true;
}
