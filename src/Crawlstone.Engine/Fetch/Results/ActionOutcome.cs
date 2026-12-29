using System.Text.Json.Serialization;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Fetch.Results;

/// <summary>
/// How one action of a request went.
/// </summary>
/// <param name="Index">Its place in the request, from 0.</param>
/// <param name="Type">The name of its kind, such as <c>click</c>.</param>
/// <param name="Status">Whether it ran.</param>
/// <param name="Duration">How long it took, as <c>durationMs</c> in JSON.</param>
/// <param name="Error">Why it did not run to its end, <c>null</c> when it did.</param>
public sealed record ActionOutcome(
    int Index,
    string Type,
    ActionStatus Status,
    [property: JsonPropertyName("durationMs"), JsonConverter(typeof(MillisecondsConverter))] TimeSpan Duration,
    string? Error);
