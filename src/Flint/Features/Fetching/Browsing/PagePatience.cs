namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// How long Flint waits for what may never come: a page's elements, or the next page. As long as it has waited, so much
/// must be left of the caller's time and of the running action's, to read the page that is there.
/// </summary>
internal sealed class PagePatience(TimeSpan timeout, NetworkClock clock)
{
    private readonly long _start = clock.Now;

    private volatile Deadline? _action;

    /// <summary>What is left of the caller's time, or of the action's when that is less.</summary>
    public TimeSpan Left
    {
        get
        {
            var ofRequest = timeout - clock.Since(_start);

            return _action?.Remaining is { } ofAction && ofAction < ofRequest
                ? ofAction
                : ofRequest;
        }
    }

    /// <summary>The longest wait that begins now.</summary>
    public TimeSpan Longest => Left > TimeSpan.Zero ? Left / 2 : TimeSpan.Zero;

    /// <summary>From here on the action's own limit counts too, until the next one's or none.</summary>
    public void KeepWithin(Deadline? action) => _action = action;
}
