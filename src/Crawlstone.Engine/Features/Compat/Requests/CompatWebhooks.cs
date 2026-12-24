using System.Text.Json;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Scraping.Requests;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>
/// From Firecrawl's `webhook` to Crawlstone's. No refusal quotes the address, which may be a password.
/// </summary>
internal static class CompatWebhooks
{
    private const string Field = "webhook";

    public static JobWebhook? Of(JsonElement? sent) =>
        sent switch
        {
            null or { ValueKind: JsonValueKind.Null } => null,
            { ValueKind: JsonValueKind.String } address => Of(new CompatWebhook { Url = address.GetString() }, Field),
            { ValueKind: JsonValueKind.Object } json => Of(CompatJson.Read<CompatWebhook>(json, Field), $"{Field}.url"),
            _ => throw CompatRefusals.Of(Field, $"`{Field}` must be an address or an object with a `url`.")
        };

    private static JobWebhook Of(CompatWebhook sent, string urlField)
    {
        var webhook = new JobWebhook
        {
            Url = UrlOf(sent.Url, urlField),
            Headers = sent.Headers ?? new Dictionary<string, string>(),
            Metadata = MetadataOf(sent.Metadata)
        };

        return sent.Events is null or []
            ? webhook
            : webhook with
            {
                Events = EventsOf(sent.Events)
            };
    }

    private static Uri UrlOf(string? sent, string field) =>
        Uri.TryCreate(sent, UriKind.Absolute, out var url) && TargetUrl.IsWeb(url)
            ? url
            : throw CompatRefusals.Of(field, $"`{field}` must be an http or https address.");

    // Crawlstone sends texts back; a number or an object goes as its JSON
    private static Dictionary<string, string> MetadataOf(IReadOnlyDictionary<string, JsonElement>? sent) =>
        (sent ?? new Dictionary<string, JsonElement>())
            .Where(entry => entry.Value.ValueKind is not JsonValueKind.Null)
            .ToDictionary(entry => entry.Key, entry => entry.Value.ToString());

    private static List<WebhookEvent> EventsOf(IReadOnlyList<string> sent) =>
        [.. sent.SelectMany((name, index) => EventsOf(name, $"{Field}.events[{index}]")).Distinct()];

    // Firecrawl calls every end `completed`, so whoever waits for that hears of a failure too
    private static WebhookEvent[] EventsOf(string name, string field) =>
        name switch
        {
            "started" => [WebhookEvent.Started],
            "page" => [WebhookEvent.Page],
            "completed" => [WebhookEvent.Completed, WebhookEvent.Failed],
            "failed" => [WebhookEvent.Failed],
            _ => throw CompatRefusals.Of(
                field, $"`{field}` must be `started`, `page`, `completed` or `failed`.")
        };
}
