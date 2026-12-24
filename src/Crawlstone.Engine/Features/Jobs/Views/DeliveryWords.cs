using Crawlstone.Engine.Features.Jobs.Webhooks;

namespace Crawlstone.Engine.Features.Jobs.Views;

// What a delivery came to, from fixed words alone: an error of the sender can name the receiver's host
internal static class DeliveryWords
{
    private const string NoAnswerInTime = "The receiver gave no answer within";

    public static string AnswerOf(WebhookDelivery delivery)
    {
        if (delivery is { State: WebhookDeliveryState.Pending, Error: WebhookClient.NoSecret })
            return "Needs a signing secret";

        if (delivery.Attempts is [.., var last])
            return last.StatusCode is { } status ? $"Answered HTTP {status}" : FailureOf(last.Error);

        return delivery.State switch
        {
            WebhookDeliveryState.Delivered => "Delivered",
            WebhookDeliveryState.GivenUp => UnsentOf(delivery.Error),
            _ => "Not tried yet"
        };
    }

    private static string FailureOf(string? error) =>
        error switch
        {
            not null when error.StartsWith(NoAnswerInTime, StringComparison.Ordinal) => "No answer in time",
            _ => ReasonOf(error) ?? "Couldn't reach the receiver"
        };

    private static string UnsentOf(string? error) => ReasonOf(error) ?? "Not sent";

    // Crawlstone's own reasons, for which nothing was sent
    private static string? ReasonOf(string? error) =>
        error switch
        {
            "Crawlstone failed on this event." => "Crawlstone couldn't send it",
            "The page has expired." => "The page had expired",
            "The request of this job can't be read anymore." => "The job's request couldn't be read",
            WebhookLaneChange.StaysSilent => "Not sent, the receiver gave no answer before",
            WebhookLaneChange.Cancelled => "Not sent, the job was cancelled",
            WebhookClient.HttpsOnly => "Not sent, the settings allow https only",
            WebhookClient.NoSecret => "Not sent, there was no signing secret",
            _ => null
        };
}
