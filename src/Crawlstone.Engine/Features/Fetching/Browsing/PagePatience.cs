namespace Crawlstone.Engine.Features.Fetching.Browsing;

// Half the caller's time is kept to read the page; a fifth where an element is awaited or an action runs
internal sealed class PagePatience(TimeSpan timeout, NetworkClock clock)
{
    private const double MostByItself = 0.5;

    private const double MostForCaller = 0.8;

    private readonly long _start = clock.Now;

    private volatile Deadline? _action;

    private volatile CallerWaits _pending = CallerWaits.None;

    private volatile CallerWaits _pendingActions = CallerWaits.None;

    // What the caller has yet to wait for before the actions; whoever begins a part states the rest
    public CallerWaits Pending
    {
        get => _pending;
        set => _pending = value;
    }

    // What the actions still wait for; if none will run their times drop, but an element may come on the way home
    public CallerWaits PendingActions
    {
        get => IsElsewhere() ? _pendingActions with { Time = TimeSpan.Zero } : _pendingActions;
        set => _pendingActions = value;
    }

    // Whether the page stands on a site where none of the actions to come will run
    public Func<bool> IsElsewhere { get; set; } = () => false;

    // Whether an action is under way, whose own limit counts too
    public bool IsWithinAction => _action is not null;

    // The longest wait that begins now, half of what the request and the running action have left for the page
    public TimeSpan Longest => Shorter(WithoutWaits(OfRequest), OfAction) * MostByItself;

    // The longest wait for the elements of the page
    public TimeSpan LongestForElements => Shorter(ByItself(OfRequest), OfAction * MostForCaller);

    // Whether it is the action's limit that ends such a wait: behind the action the page has the rest of its time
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

    // Whether the next page has had its time, and the rest is needed for the one before it
    public bool HasEnded(TimeSpan waited)
    {
        var ofRequest = waited + OfRequest;
        var most = Pending.HasSelector || PendingActions.HasSelector
            ? WithoutWaits(ofRequest) * MostForCaller
            : ByItself(ofRequest);

        return waited >= most || waited >= (waited + OfAction) * MostForCaller;
    }

    // From here on the action's own limit counts too, until the next one's or none
    public void KeepWithin(Deadline? action) => _action = action;

    // The page's share of a time: the caller's own waits are none of it, and of the rest a fifth is kept
    private TimeSpan ByItself(TimeSpan time) => Shorter(time * MostByItself, WithoutWaits(time) * MostForCaller);

    private TimeSpan WithoutWaits(TimeSpan time)
    {
        var waits = Pending.Time + PendingActions.Time;

        return time > waits
            ? time - waits
            : TimeSpan.Zero;
    }

    private static TimeSpan Shorter(TimeSpan one, TimeSpan other) => one < other ? one : other;
}
