using System.Text.Json;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Firecrawl.Jobs;

// No refusal quotes the address, which may be a password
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
            Headers = HeadersOf(sent.Headers),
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

    // The body is JSON whatever a caller says, and one who says so means no harm
    private static Dictionary<string, string> HeadersOf(IReadOnlyDictionary<string, string>? sent) =>
        (sent ?? new Dictionary<string, string>())
            .Where(header => !header.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
            .ToDictionary(header => header.Key, header => header.Value);

    // Crawlstone sends texts back; anything else goes as its JSON
    private static Dictionary<string, string> MetadataOf(IReadOnlyDictionary<string, JsonElement>? sent) =>
        (sent ?? new Dictionary<string, JsonElement>())
            .Where(entry => entry.Value.ValueKind is not JsonValueKind.Null)
            .ToDictionary(entry => entry.Key, entry => TextOf(entry.Value));

    private static string TextOf(JsonElement value) =>
        value.ValueKind is JsonValueKind.String
            ? value.GetString()!
            : value.GetRawText();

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
