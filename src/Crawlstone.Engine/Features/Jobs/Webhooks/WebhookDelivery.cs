namespace Crawlstone.Engine.Features.Jobs.Webhooks;

// The receiver's address is left out: it can hold a secret
/// <summary>
/// One event of a job on its way to the receiver, and what became of it.
/// It is saved with the change it tells about.
/// </summary>
public sealed record WebhookDelivery
{
    /// <summary>
    /// Id of the delivery, by which the receiver knows a repeated one.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// The job the event is about.
    /// </summary>
    public required Guid JobId { get; init; }

    /// <summary>
    /// The position among the events of the job, from 1.
    /// </summary>
    public required int Number { get; init; }

    /// <summary>
    /// What happened.
    /// </summary>
    public required WebhookEvent Event { get; init; }

    /// <summary>
    /// The page of a page event, <c>null</c> for the other events.
    /// </summary>
    public Guid? PageId { get; init; }

    /// <summary>
    /// When the event happened.
    /// </summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// The pages of the job without the skipped ones at that time.
    /// </summary>
    public int Total { get; init; }

    /// <summary>
    /// The completed pages at that time.
    /// </summary>
    public int Completed { get; init; }

    /// <summary>
    /// The failed pages at that time.
    /// </summary>
    public int Failed { get; init; }

    /// <summary>
    /// Whether the event has reached the receiver.
    /// </summary>
    public WebhookDeliveryState State { get; init; }

    /// <summary>
    /// From when on the event is due; a resting lane can hold it back longer.
    /// </summary>
    public required DateTimeOffset DueAt { get; init; }

    /// <summary>
    /// How many tries were made, the number of <see cref="Attempts"/>, kept for the index.
    /// </summary>
    public int Tries { get; init; }

    /// <summary>
    /// The tries so far, the oldest first.
    /// </summary>
    public IReadOnlyList<WebhookAttempt> Attempts { get; init; } = [];

    /// <summary>
    /// Why it was given up, or what it waits for besides its time; <c>null</c> otherwise.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// The delivery given up for this reason.
    /// </summary>
    public WebhookDelivery GivenUp(string error) =>
        this with
        {
            State = WebhookDeliveryState.GivenUp,
            Error = error
        };

    // What a try made of it: delivered, due again later or given up
    internal WebhookDelivery After(WebhookResult result, DateTimeOffset now)
    {
        if (result.IsPointless) return GivenUp(result.Error!);

        if (result.IsUnsigned)
            return this with
            {
                Error = result.Error
            };

        var tried = WithAttempt(result, now);

        if (result.IsDelivered)
            return tried with
            {
                State = WebhookDeliveryState.Delivered
            };

        return WebhookSchedule.NextAfter(tried.Tries, now) is { } next
            ? tried with
            {
                DueAt = next
            }
            : tried.GivenUp(result.Error!);
    }

    private WebhookDelivery WithAttempt(WebhookResult result, DateTimeOffset now)
    {
        var attempt = new WebhookAttempt(now, result.StatusCode, result.Error, (long)result.Duration.TotalMilliseconds);

        return this with
        {
            Tries = Tries + 1,
            Attempts = [.. Attempts, attempt],
            Error = null
        };
    }
}
