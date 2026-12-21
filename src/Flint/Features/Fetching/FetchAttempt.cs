using System.Text.Json.Serialization;
using Flint.Infrastructure.Json;

namespace Flint.Features.Fetching;

public sealed record FetchAttempt(
    FetchRung Rung,
    AttemptOutcome Outcome,
    string? Reason,
    int? StatusCode,
    [property: JsonPropertyName("durationMs"), JsonConverter(typeof(MillisecondsConverter))] TimeSpan Duration);
