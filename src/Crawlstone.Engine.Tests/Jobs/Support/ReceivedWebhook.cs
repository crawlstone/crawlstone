using System.Text.Json.Nodes;

namespace Crawlstone.Engine.Tests.Jobs.Support;

public sealed record ReceivedWebhook(string Body, IReadOnlyDictionary<string, string> Headers)
{
    public JsonNode Json => JsonNode.Parse(Body)!;

    public string Type => Json["type"]!.GetValue<string>();

    public string Id => Json["id"]!.GetValue<string>();

    public bool IsSignedWith(string secret) =>
        Headers["X-Crawlstone-Signature"] == WebhookReceiver.SignatureOf(Body, secret);
}
