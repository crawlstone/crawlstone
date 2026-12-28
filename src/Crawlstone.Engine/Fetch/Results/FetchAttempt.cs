using System.Text.Json.Serialization;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Fetch.Results;

/// <summary>
/// One try to get a page, by plain HTTP or a browser, direct or through a proxy.
/// </summary>
/// <param name="Rung">The way the page was asked for.</param>
/// <param name="Outcome">What the try brought.</param>
/// <param name="Reason">Why it brought no good page, or <c>null</c>.</param>
/// <param name="StatusCode">HTTP status of the page the try got, or <c>null</c> when it got none.</param>
/// <param name="Duration">How long the try took.</param>
public sealed record FetchAttempt(
    FetchRung Rung,
    AttemptOutcome Outcome,
    string? Reason,
    int? StatusCode,
    [property: JsonPropertyName("durationMs"), JsonConverter(typeof(MillisecondsConverter))] TimeSpan Duration);
