using System.Text.Json.Nodes;

namespace Crawlstone.Engine.Tests.Features.Jobs.Support;

public sealed record ReceivedWebhook(string Body, IReadOnlyDictionary<string, string> Headers)
{
    public JsonNode Json => JsonNode.Parse(Body)!;

    public string Type => Json["type"]!.GetValue<string>();

    public string Id => Json["id"]!.GetValue<string>();
}
