using System.Text.Json.Serialization;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Features.Fetching;

public sealed record FetchAttempt(
    FetchRung Rung,
    AttemptOutcome Outcome,
    string? Reason,
    int? StatusCode,
    [property: JsonPropertyName("durationMs"), JsonConverter(typeof(MillisecondsConverter))] TimeSpan Duration);
