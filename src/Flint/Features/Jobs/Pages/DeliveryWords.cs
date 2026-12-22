using Flint.Features.Jobs.Webhooks;

namespace Flint.Features.Jobs.Pages;

// What a delivery came to, from fixed words alone: an error of the sender can name the receiver's host
internal static class DeliveryWords
{
    private const string NoAnswerInTime = "The receiver gave no answer within";

    public static string AnswerOf(WebhookDelivery delivery)
    {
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
            "Flint failed on this event." => "Flint couldn't send it",
            _ => "Couldn't reach the receiver"
        };

    private static string UnsentOf(string? error) =>
        error switch
        {
            "The page has expired." => "The page had expired",
            "The request of this job can't be read anymore." => "The job's request couldn't be read",
            _ => "Not sent"
        };
}
