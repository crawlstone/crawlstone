using Crawlstone.Engine.Features.Jobs.Webhooks;

namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// One event of a job's webhook, without anything of the receiver.
/// </summary>
/// <param name="Number">The position among the events of the job, from 1.</param>
/// <param name="Event">What happened.</param>
/// <param name="Page">
/// The address of the page of a page event, <c>null</c> otherwise or once the page is deleted.
/// </param>
/// <param name="State">Whether the event has reached the receiver.</param>
/// <param name="Tries">How many tries were made.</param>
/// <param name="Answer">What became of the last try, in words that never name the receiver.</param>
/// <param name="NextTryAt">When the event is due, <c>null</c> for none; a silent receiver can delay it more.</param>
public sealed record DeliveryRow(
    int Number,
    WebhookEvent Event,
    Uri? Page,
    WebhookDeliveryState State,
    int Tries,
    string Answer,
    DateTimeOffset? NextTryAt
);
