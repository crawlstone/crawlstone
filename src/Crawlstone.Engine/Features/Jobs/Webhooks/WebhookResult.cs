namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>What came of one try: an answer, silence, or nothing that could be sent.</summary>
internal sealed record WebhookResult(int? StatusCode, string? Error, TimeSpan Duration)
{
    public bool IsDelivered => StatusCode is >= 200 and < 300;

    public bool IsAnswered => StatusCode is not null;

    // The receiver's fault, which holds for the other deliveries of the job too
    public bool IsSilence { get; private init; }

    // Nothing is wrong with the event or its receiver, so it waits and no try is used up
    public bool IsUnsigned { get; private init; }

    // Another try would end the same way
    public bool IsPointless { get; private init; }

    public static WebhookResult Answered(int statusCode, TimeSpan duration) =>
        new(
            statusCode,
            statusCode is >= 200 and < 300 ? null : $"The receiver answered {statusCode}.",
            duration);

    public static WebhookResult Unanswered(string error, TimeSpan duration) =>
        new(null, error, duration)
        {
            IsSilence = true
        };

    /// <summary>Crawlstone's own fault, before anything was sent.</summary>
    public static WebhookResult Unsent(string error) => new(null, error, TimeSpan.Zero);

    public static WebhookResult Unsigned(string error) =>
        new(null, error, TimeSpan.Zero)
        {
            IsUnsigned = true
        };

    public static WebhookResult Pointless(string error) =>
        new(null, error, TimeSpan.Zero)
        {
            IsPointless = true
        };
}
