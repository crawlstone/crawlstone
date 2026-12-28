using System.Diagnostics;
using System.Diagnostics.Metrics;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Fetch.Ladder;

internal static class FetchTelemetry
{
    private const string Name = "Crawlstone.Fetch";

    private static readonly Meter Meter = new(Name);

    private static readonly ActivitySource Source = new(Name);

    private static readonly Counter<long> Refusals = Meter.CreateCounter<long>(
        "crawlstone.gateway.refused", description: "Connections of a page the gateway did not make, by reason");

    private static readonly UpDownCounter<long> OpenPages = Meter.CreateUpDownCounter<long>(
        "crawlstone.browser.pages", description: "Pages open in Chrome");

    private static readonly Counter<long> Restarts = Meter.CreateCounter<long>(
        "crawlstone.browser.restarts", description: "Chromes taken out of use, by reason");

    private static readonly Counter<long> Escalations = Meter.CreateCounter<long>(
        "crawlstone.ladder.escalations", description: "Climbs to a higher rung, by the rung left and why");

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

    public static void RecordEscalation(LadderStep from)
    {
        var tags = new TagList
        {
            { "from", from.Rung.ToString().ToLowerInvariant() },
            { "reason", from.Result.ToString().ToLowerInvariant() }
        };

        Escalations.Add(1, tags);
    }

    public static void CountPage(int change) => OpenPages.Add(change);

    public static void CountRestart(string reason) =>
        Restarts.Add(1, new KeyValuePair<string, object?>("reason", reason));

    public static void Record(System.Diagnostics.Activity? activity, FetchAttempt attempt)
    {
        activity?.SetTag("crawlstone.outcome", attempt.Outcome.ToString().ToLowerInvariant());
        if (attempt.StatusCode is { } status) activity?.SetTag("http.response.status_code", status);
        if (attempt.Outcome is AttemptOutcome.Failed) activity?.SetStatus(ActivityStatusCode.Error, attempt.Reason);
    }
}
