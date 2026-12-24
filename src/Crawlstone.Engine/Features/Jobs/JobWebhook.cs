using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>Where a job reports to.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record JobWebhook
{
    public required Uri Url { get; init; }

    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();

    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();

    public IReadOnlyList<WebhookEvent> Events { get; init; } = Enum.GetValues<WebhookEvent>();
}
