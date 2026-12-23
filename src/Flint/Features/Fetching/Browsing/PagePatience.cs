namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// How long Flint waits for what may never come: a page's elements, or the next page. Of the caller's time half is kept
/// to read the page that is there. Where the caller waits for an element, and of an action's own limit, it is a fifth.
/// </summary>
internal sealed class PagePatience(TimeSpan timeout, NetworkClock clock)
{
    private const double MostByItself = 0.5;

    private const double MostForCaller = 0.8;

    private readonly long _start = clock.Now;

    private volatile Deadline? _action;

    private volatile bool _awaitsSelector;

    /// <summary>
    /// Whether the caller waits for an element that isn't there yet. It may come with the next page, so that one has
    /// longer.
    /// </summary>
    public bool AwaitsSelector
    {
        get => _awaitsSelector;
        set => _awaitsSelector = value;
    }

    /// <summary>Whether an action is under way, whose own limit counts too.</summary>
    public bool IsWithinAction => _action is not null;

    /// <summary>The longest wait that begins now, half of what is left of the request and of the running action.</summary>
    public TimeSpan Longest => Shorter(OfRequest, OfAction) * MostByItself;

    /// <summary>The longest wait for the elements of the page.</summary>
    public TimeSpan LongestForElements => Shorter(OfRequest * MostByItself, OfAction * MostForCaller);

    /// <summary>
    /// Whether it is the action's limit that ends such a wait: behind the action the page has the rest of its time.
    /// </summary>
    public bool IsShortOfAction => OfAction * MostForCaller < OfRequest * MostByItself;

    private TimeSpan OfRequest
    {
        get
        {
            var left = timeout - clock.Since(_start);

            return left > TimeSpan.Zero
                ? left
                : TimeSpan.Zero;
        }
    }

    private TimeSpan OfAction => _action?.Remaining ?? TimeSpan.MaxValue / 2;

    /// <summary>Whether the next page has been waited for so long that the rest is needed for the one before it.</summary>
    public bool HasEnded(TimeSpan waited)
    {
        var ofRequest = _awaitsSelector ? MostForCaller : MostByItself;

        return waited >= (waited + OfRequest) * ofRequest
            || waited >= (waited + OfAction) * MostForCaller;
    }

    /// <summary>From here on the action's own limit counts too, until the next one's or none.</summary>
    public void KeepWithin(Deadline? action) => _action = action;

    private static TimeSpan Shorter(TimeSpan one, TimeSpan other) => one < other ? one : other;
}
