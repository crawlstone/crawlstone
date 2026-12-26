namespace Crawlstone.Engine.Features.Jobs.Webhooks;

// While the receiver is silent all events wait and one is tried, or each would run into the timeout
/// <summary>
/// The queue of a job's events to their receiver, stored until the last one is done with.
/// </summary>
public sealed record WebhookLane
{
    /// <summary>
    /// How long the events rest that nothing can sign, before the next look for a secret.
    /// </summary>
    public static readonly TimeSpan UnsignedRest = TimeSpan.FromMinutes(1);

    /// <summary>
    /// How old an event gets without a secret before it is given up.
    /// </summary>
    public static readonly TimeSpan LongestUnsigned = TimeSpan.FromHours(12);

    /// <summary>
    /// The id of the job.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Marks whose turn it is to deliver, on whichever instance; <c>null</c> once it was given back.
    /// </summary>
    public Guid? Hold { get; init; }

    /// <summary>
    /// From when on whoever has the hold counts as gone.
    /// </summary>
    public DateTimeOffset? HeldUntil { get; init; }

    /// <summary>
    /// Since when the receiver is silent, counted anew after events were given up; <c>null</c> while it answers.
    /// </summary>
    public DateTimeOffset? SilentSince { get; init; }

    /// <summary>
    /// How many rounds of tries in a row got no answer, counted anew after events were given up.
    /// </summary>
    public int SilentTries { get; init; }

    /// <summary>
    /// Until when nothing is sent, <c>null</c> when the lane does not rest.
    /// </summary>
    public DateTimeOffset? RestsUntil { get; init; }

    /// <summary>
    /// Whether the last try found no secret to sign with.
    /// </summary>
    public bool IsUnsigned { get; init; }

    /// <summary>
    /// Whether whoever takes the lane next gives up all waiting events but the job's end.
    /// </summary>
    public bool IsCancelled { get; init; }

    /// <summary>
    /// The name of the lock to take before writing or deleting a job's lane or deliveries.
    /// Take the job's lock first when you need both.
    /// </summary>
    public static string LockOf(Guid jobId) => $"crawlstone_webhook:{jobId}";

    /// <summary>
    /// Whether nobody holds the lane and it does not rest.
    /// </summary>
    public bool IsFree(DateTimeOffset now) => !(HeldUntil > now) && !(RestsUntil > now);

    public WebhookLane Taken(Guid hold, DateTimeOffset until) =>
        this with
        {
            Hold = hold,
            HeldUntil = until
        };

    // Without the hold too, or a sender that comes back late saves what was given up as it knew it
    public WebhookLane Dropped() =>
        this with
        {
            Hold = null,
            HeldUntil = null,
            IsCancelled = false
        };

    public WebhookLane Released() =>
        this with
        {
            Hold = null,
            HeldUntil = null
        };

    public WebhookLane Heard() =>
        this with
        {
            SilentSince = null,
            SilentTries = 0,
            RestsUntil = null
        };

    // A cancelled one is dropped at once
    public WebhookLane Unsigned(DateTimeOffset restsUntil) =>
        this with
        {
            IsUnsigned = true,
            RestsUntil = IsCancelled ? null : restsUntil
        };

    public WebhookLane Signed() =>
        this with
        {
            IsUnsigned = false
        };

    public WebhookLane Silent(DateTimeOffset since, int tries, DateTimeOffset restsUntil) =>
        this with
        {
            SilentSince = since,
            SilentTries = tries,
            RestsUntil = restsUntil
        };
}
