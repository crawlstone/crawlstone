using System.Text.Json.Serialization;
using Crawlstone.Infrastructure.Json;

namespace Crawlstone.Features.Fetching;

public sealed record FetchAttempt(
    FetchRung Rung,
    AttemptOutcome Outcome,
    string? Reason,
    int? StatusCode,
    [property: JsonPropertyName("durationMs"), JsonConverter(typeof(MillisecondsConverter))] TimeSpan Duration);
