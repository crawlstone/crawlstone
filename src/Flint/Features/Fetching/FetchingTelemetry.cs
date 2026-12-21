using System.Diagnostics;

namespace Flint.Features.Fetching;

internal static class FetchingTelemetry
{
    private static readonly ActivitySource Source = new("Flint.Fetching");

    // Host and path only: a query can hold a secret
    public static System.Diagnostics.Activity? StartAttempt(FetchRung rung, Uri url)
    {
        var activity = Source.StartActivity($"fetch.{rung.ToString().ToLowerInvariant()}", ActivityKind.Client);
        activity?.SetTag("server.address", url.IdnHost);
        activity?.SetTag("url.path", url.AbsolutePath);

        return activity;
    }

    public static void Record(System.Diagnostics.Activity? activity, FetchAttempt attempt)
    {
        activity?.SetTag("flint.outcome", attempt.Outcome.ToString().ToLowerInvariant());
        if (attempt.StatusCode is { } status) activity?.SetTag("http.response.status_code", status);
        if (attempt.Outcome is AttemptOutcome.Failed) activity?.SetStatus(ActivityStatusCode.Error, attempt.Reason);
    }
}
