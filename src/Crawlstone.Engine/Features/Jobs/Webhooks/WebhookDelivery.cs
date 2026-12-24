namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// One event of a job on its way to the receiver, and what became of it. It is saved with the change it tells about.
/// The receiver's address is left out: it can hold a secret.
/// </summary>
public sealed record WebhookDelivery
{
    // The receiver knows a repeated delivery by it
    public required Guid Id { get; init; }

    public required Guid JobId { get; init; }

    // The events of a job in their order, from 1
    public required int Number { get; init; }

    public required WebhookEvent Event { get; init; }

    public Guid? PageId { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    // The pages of the job at that time
    public int Total { get; init; }

    public int Completed { get; init; }

    public int Failed { get; init; }

    public WebhookDeliveryState State { get; init; }

    public required DateTimeOffset DueAt { get; init; }

    // Those of `Attempts`, for the index
    public int Tries { get; init; }

    public IReadOnlyList<WebhookAttempt> Attempts { get; init; } = [];

    // Why it was given up, or what it waits for besides its time
    public string? Error { get; init; }

    public WebhookDelivery GivenUp(string error) =>
        this with
        {
            State = WebhookDeliveryState.GivenUp,
            Error = error
        };

    /// <summary>What a try made of it: delivered, due again later or given up.</summary>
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
