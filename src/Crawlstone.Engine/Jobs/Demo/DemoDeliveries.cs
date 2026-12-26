using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Webhooks;

namespace Crawlstone.Engine.Jobs.Demo;

// The events of one job's webhook, in every state: delivered, given up and due again. No lane, so none is ever sent
internal static class DemoDeliveries
{
    public static IReadOnlyList<WebhookDelivery> Of(
        DemoJob job, IReadOnlyList<JobPage> pages, DateTimeOffset startedAt, DateTimeOffset dueAt)
    {
        var events = new List<(WebhookEvent Event, Guid? Page)>
        {
            (WebhookEvent.Started, null)
        };

        events.AddRange(pages.Select(page => (WebhookEvent.Page, (Guid?)page.Id)));
        events.Add((WebhookEvent.Completed, null));

        var told = events.Select((entry, index) =>
            new DemoEvent(index + 1, entry.Event, entry.Page, startedAt.AddSeconds(index * 4)));

        return [.. told.Select(entry => DeliveryOf(job, entry, dueAt))];
    }

    private static WebhookDelivery DeliveryOf(DemoJob job, DemoEvent told, DateTimeOffset dueAt)
    {
        var (number, at) = (told.Number, told.At);
        var delivery = new WebhookDelivery
        {
            Id = new Guid(job.Number, 0x0523, 0x4001, 0x80, 0, 0, 0, 0, 0, (byte)(number >> 8), (byte)number),
            JobId = job.Id,
            Number = number,
            Event = told.Event,
            PageId = told.PageId,
            CreatedAt = at,
            Total = job.Total,
            Completed = Math.Min(number - 1, job.Completed),
            DueAt = at
        };

        // Two that did not arrive: one is due again, one was given up
        return number switch
        {
            3 => GivenUp(delivery, at),
            5 => Pending(delivery, at, dueAt),
            _ => Delivered(delivery, at)
        };
    }

    private static WebhookDelivery Delivered(WebhookDelivery delivery, DateTimeOffset at) =>
        Tried(delivery, [new WebhookAttempt(at, 200, null, 143)]) with
        {
            State = WebhookDeliveryState.Delivered
        };

    private static WebhookDelivery Pending(WebhookDelivery delivery, DateTimeOffset at, DateTimeOffset dueAt)
    {
        const string error = "The receiver answered 503.";

        return Tried(delivery, [new WebhookAttempt(at, 503, error, 1_204), new(at.AddMinutes(1), 503, error, 980)]) with
        {
            DueAt = dueAt
        };
    }

    private static WebhookDelivery GivenUp(WebhookDelivery delivery, DateTimeOffset at)
    {
        const string error = "The receiver did not answer in time.";
        var attempts = Enumerable
            .Range(0, 6)
            .Select(attempt => new WebhookAttempt(at.AddMinutes(attempt * 5), null, error, 10_000));

        return Tried(delivery, [.. attempts]).GivenUp(error);
    }

    private static WebhookDelivery Tried(WebhookDelivery delivery, IReadOnlyList<WebhookAttempt> attempts) =>
        delivery with
        {
            Tries = attempts.Count,
            Attempts = attempts
        };
}
