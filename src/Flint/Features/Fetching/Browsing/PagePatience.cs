namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// How long Flint waits for what may never come: a page's elements, or the next page. Of the caller's time half is kept
/// to read the page that is there. Where the caller waits for an element, and of an action's own limit, it is a fifth.
/// A time the caller has yet to wait is no page's: of the rest a fifth is kept, whatever comes.
/// </summary>
internal sealed class PagePatience(TimeSpan timeout, NetworkClock clock)
{
    private const double MostByItself = 0.5;

    private const double MostForCaller = 0.8;

    private readonly long _start = clock.Now;

    private volatile Deadline? _action;

    private volatile CallerWaits _pending = CallerWaits.None;

    /// <summary>What the caller has yet to wait for. Whoever begins a part of it says what is left.</summary>
    public CallerWaits Pending
    {
        get => _pending;
        set => _pending = value;
    }

    /// <summary>Whether an action is under way, whose own limit counts too.</summary>
    public bool IsWithinAction => _action is not null;

    /// <summary>
    /// The longest wait that begins now, half of what the request and the running action have left for the page.
    /// </summary>
    public TimeSpan Longest => Shorter(WithoutWaits(OfRequest), OfAction) * MostByItself;

    /// <summary>The longest wait for the elements of the page.</summary>
    public TimeSpan LongestForElements => Shorter(ByItself(OfRequest), OfAction * MostForCaller);

    /// <summary>
    /// Whether it is the action's limit that ends such a wait: behind the action the page has the rest of its time.
    /// </summary>
    public bool IsShortOfAction => OfAction * MostForCaller < ByItself(OfRequest);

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

    /// <summary>Whether the next page has had its time, and the rest is needed for the one before it.</summary>
    public bool HasEnded(TimeSpan waited)
    {
        var ofRequest = waited + OfRequest;
        var most = _pending.HasSelector
            ? WithoutWaits(ofRequest) * MostForCaller
            : ByItself(ofRequest);

        return waited >= most || waited >= (waited + OfAction) * MostForCaller;
    }

    /// <summary>From here on the action's own limit counts too, until the next one's or none.</summary>
    public void KeepWithin(Deadline? action) => _action = action;

    // What a page may take of so much time that nobody has asked it to
    private TimeSpan ByItself(TimeSpan time) => Shorter(time * MostByItself, WithoutWaits(time) * MostForCaller);

    private TimeSpan WithoutWaits(TimeSpan time) =>
        time > _pending.Time
            ? time - _pending.Time
            : TimeSpan.Zero;

    private static TimeSpan Shorter(TimeSpan one, TimeSpan other) => one < other ? one : other;
}
