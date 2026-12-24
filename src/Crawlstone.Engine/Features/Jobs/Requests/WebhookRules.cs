using System.Text;
using Crawlstone.Engine.Features.Scraping.Requests;

namespace Crawlstone.Engine.Features.Jobs.Requests;

/// <summary>What a webhook may look like. No problem quotes a value, which may be a secret.</summary>
internal static class WebhookRules
{
    private const int MaxUrlLength = 4_096;

    private const int MaxMetadataBytes = 8 * 1_024;

    public static void Check(JobWebhook webhook)
    {
        Ensure("webhook.url", UrlProblemOf(webhook.Url));
        Ensure("webhook.headers", HeaderRules.ProblemOf(webhook.Headers) ?? ReservedProblemOf(webhook.Headers));
        Ensure("webhook.metadata", MetadataProblemOf(webhook.Metadata));
        Ensure("webhook.events", webhook.Events.Count == 0 ? "At least one event is needed." : null);
    }

    private static void Ensure(string field, string? problem)
    {
        if (problem is not null) throw JobRefusals.Of(field, problem);
    }

    private static string? UrlProblemOf(Uri url) =>
        url switch
        {
            { IsAbsoluteUri: false } => "The URL is not a web address.",
            { AbsoluteUri.Length: > MaxUrlLength } => $"The URL can have up to {MaxUrlLength} characters.",
            { UserInfo.Length: > 0 } => "The URL can't hold a user name or password. Send an Authorization header.",
            _ => TargetUrl.IsWeb(url) ? null : "Only http and https addresses can receive a webhook."
        };

    // They describe the body and who sent it
    private static string? ReservedProblemOf(IReadOnlyDictionary<string, string> headers) =>
        headers.Keys.FirstOrDefault(IsReserved) is { } reserved
            ? $"Crawlstone sets `{reserved}` itself."
            : null;

    private static bool IsReserved(string name) =>
        name.StartsWith("Content-", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("X-Crawlstone-", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("X-Firecrawl-", StringComparison.OrdinalIgnoreCase);

    private static string? MetadataProblemOf(IReadOnlyDictionary<string, string> metadata)
    {
        if (metadata.Values.Any(value => value is null)) return "A value can't be null.";

        return metadata.Sum(SizeOf) > MaxMetadataBytes
            ? $"The metadata can have up to {MaxMetadataBytes / 1_024} KB."
            : null;
    }

    private static int SizeOf(KeyValuePair<string, string> entry) =>
        Encoding.UTF8.GetByteCount(entry.Key) + Encoding.UTF8.GetByteCount(entry.Value);
}
