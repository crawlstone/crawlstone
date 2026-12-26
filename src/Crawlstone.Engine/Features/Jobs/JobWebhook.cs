using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// Where a job reports its events to.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record JobWebhook
{
    /// <summary>
    /// The address every delivery is posted to.
    /// </summary>
    public required Uri Url { get; init; }

    /// <summary>
    /// Headers sent with every delivery.
    /// </summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Values of the caller's own, sent back in the body of every delivery.
    /// </summary>
    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// The events to deliver, all of them by default.
    /// </summary>
    public IReadOnlyList<WebhookEvent> Events { get; init; } = Enum.GetValues<WebhookEvent>();
}
