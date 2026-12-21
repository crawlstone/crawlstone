using System.Diagnostics;
using System.Diagnostics.Metrics;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching;

internal static class FetchingTelemetry
{
    private const string Name = "Flint.Fetching";

    private static readonly Meter Meter = new(Name);

    private static readonly ActivitySource Source = new(Name);

    private static readonly Counter<long> Refusals = Meter.CreateCounter<long>(
        "flint.gateway.refused", description: "Connections of a page the gateway did not make, by reason");

    // Host and path only: a query can hold a secret
    public static System.Diagnostics.Activity? StartAttempt(FetchRung rung, Uri url)
    {
        var activity = Source.StartActivity($"fetch.{rung.ToString().ToLowerInvariant()}", ActivityKind.Client);
        activity?.SetTag("server.address", url.IdnHost);
        activity?.SetTag("url.path", url.AbsolutePath);

        return activity;
    }

    public static void RecordRefusal(ErrorCode reason) =>
        Refusals.Add(1, new KeyValuePair<string, object?>("reason", ErrorCatalog.Of(reason).Code));

    public static void Record(System.Diagnostics.Activity? activity, FetchAttempt attempt)
    {
        activity?.SetTag("flint.outcome", attempt.Outcome.ToString().ToLowerInvariant());
        if (attempt.StatusCode is { } status) activity?.SetTag("http.response.status_code", status);
        if (attempt.Outcome is AttemptOutcome.Failed) activity?.SetStatus(ActivityStatusCode.Error, attempt.Reason);
    }
}
