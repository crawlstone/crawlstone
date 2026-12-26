namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// Whether an event has reached its receiver.
/// </summary>
public enum WebhookDeliveryState
{
    /// <summary>
    /// Waits for its first or next try.
    /// </summary>
    Pending,

    /// <summary>
    /// The receiver answered with a 2xx status.
    /// </summary>
    Delivered,

    /// <summary>
    /// No further try is made.
    /// </summary>
    GivenUp
}
