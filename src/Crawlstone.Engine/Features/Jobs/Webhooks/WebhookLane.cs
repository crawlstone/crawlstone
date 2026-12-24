namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// The way of a job's events to their receiver, there until the last one is done with. A receiver that is silent has
/// all of them wait: one try shows whether it is back, where ten thousand would each run into the timeout.
/// </summary>
public sealed record WebhookLane
{
    /// <summary>How long the events rest that nothing can sign, before the next look for a secret.</summary>
    public static readonly TimeSpan UnsignedRest = TimeSpan.FromMinutes(1);

    /// <summary>How old an event gets without a secret before it is given up, well before its job expires.</summary>
    public static readonly TimeSpan LongestUnsigned = TimeSpan.FromHours(12);

    // The job's
    public required Guid Id { get; init; }

    // Whose turn it is to deliver, on whichever instance
    public Guid? Hold { get; init; }

    // From then on whoever has the hold counts as gone
    public DateTimeOffset? HeldUntil { get; init; }

    // The first try that nobody answered since the last answer
    public DateTimeOffset? SilentSince { get; init; }

    public int SilentTries { get; init; }

    public DateTimeOffset? RestsUntil { get; init; }

    // The last look found no secret, which every waiting event says
    public bool IsUnsigned { get; init; }

    // Whoever takes the lane next gives up what waits instead of sending it, all but the job's end
    public bool IsCancelled { get; init; }

    /// <summary>
    /// What everyone takes who writes or deletes the lane or its deliveries, or one of them saves what the other took
    /// away. Whoever needs the job's lock too takes that one first.
    /// </summary>
    public static string LockOf(Guid jobId) => $"crawlstone_webhook:{jobId}";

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
