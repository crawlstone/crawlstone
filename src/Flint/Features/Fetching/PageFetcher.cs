using Flint.Features.Fetching.Browsing;
using Flint.Features.Fetching.Http;
using Flint.Features.Fetching.Judging;
using Flint.Features.Fetching.Ladder;
using Flint.Features.Fetching.Robots;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching;

/// <summary>Fetches a page over the cheapest rung that gets it, and climbs where a dearer one can help.</summary>
internal sealed partial class PageFetcher(
    LadderRungs rungs, HostProfiles profiles, IEgressProxies proxies, EgressNetwork network, RobotsPolicy robots,
    RetryAfter retryAfter, NetworkClock clock, ILogger<PageFetcher> logger)
    : IPageFetcher
{
    // A site that asks for more is asked again by the caller, not within this request
    private static readonly TimeSpan LongestRetryWait = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan LongestNote = TimeSpan.FromSeconds(2);

    // What a plain request may take of the time while a browser could still follow
    private const double ShareOfHttp = 0.4;

    public async Task<FetchOutcome> FetchAsync(FetchRequest request, CancellationToken cancellationToken)
    {
        EnsureSupported(request);
        using var deadline = new Deadline(request.Timeout, clock, cancellationToken);

        try
        {
            return await ClimbAsync(request, deadline);
        }
        catch (OperationCanceledException exception) when (deadline.HasPassed)
        {
            throw new FlintException(TimedOut(request.Timeout), exception);
        }
    }

    // Better than a page that silently lacks what was asked for
    private static void EnsureSupported(FetchRequest request)
    {
        if (request.Needs.Actions.Count > 0)
            throw new FlintException(new FlintError(
                ErrorCode.Unprocessable, "This request has actions, which Flint can't perform yet"));
    }

    private async Task<FetchOutcome> ClimbAsync(FetchRequest request, Deadline deadline)
    {
        var isRemembered = CanRemember(request);
        var memory = isRemembered
            ? await profiles.FindAsync(request.Url, deadline.Token)
            : HostMemory.None;

        var climb = new Climb(request, memory, deadline);
        await PickProxyAsync(climb);
        var start = NextRung(climb) ?? throw Unavailable(request);
        await EnsureAllowedAsync(climb, start);

        for (FetchRung? rung = start; rung is not null; rung = NextRung(climb))
        {
            await TryAsync(climb, rung.Value);
            await PickProxyAsync(climb);
        }

        if (isRemembered) await LearnAsync(climb);
        return climb.Finish();
    }

    // Whether the host needs a browser or a proxy shows only where the request leaves both open
    private static bool CanRemember(FetchRequest request) =>
        request is { Purpose: FetchPurpose.Page, Proxy: not ProxyUse.Always, Needs.Mode: BrowserMode.Auto }
        && !request.Needs.RequiresBrowser;

    private static FlintException Unavailable(FetchRequest request)
    {
        var error = request.Proxy is ProxyUse.Always
            ? new FlintError(ErrorCode.InvalidRequest, "This request asks for a proxy, and none is available")
            : new FlintError(ErrorCode.Unprocessable, "This request needs a browser, and none is available");

        return new FlintException(error);
    }

    private FetchRung? NextRung(Climb climb) => LadderPlanner.Next(climb.Situation(rungs.HasBrowser));

    private async Task PickProxyAsync(Climb climb)
    {
        if (climb.Request.Proxy is ProxyUse.Never || climb.HasProxy) return;

        try
        {
            climb.Proxy = await proxies.PickAsync(climb.Request, climb.TriedProxies, climb.Deadline.Token);
        }
        catch (OperationCanceledException) when (climb.Steps.Count > 0 && climb.Deadline.HasPassed)
        {
            // What was found or what failed so far is the answer
            climb.Proxy = null;
        }
    }

    // A proxy that is down fails on robots.txt already, and must not stand for the site
    private async Task EnsureAllowedAsync(Climb climb, FetchRung start)
    {
        while (true)
        {
            var egress = climb.EgressOf(start);

            try
            {
                await EnsureAllowedAsync(climb.Request, egress, climb.Deadline.Token);
                return;
            }
            catch (FlintException exception) when (egress.Proxy is not null && IsUnreachable(exception))
            {
                climb.SkipProxy();
                await PickProxyAsync(climb);
                if (climb.Proxy is null) throw;
            }
        }
    }

    private static bool IsUnreachable(FlintException exception) =>
        NetworkFailures.StageOf(exception) is FailureStage.Unreachable;

    private async Task EnsureAllowedAsync(FetchRequest request, Egress egress, CancellationToken cancellationToken)
    {
        // Before robots.txt, whose own failure would hide that the address is refused or unknown
        await network.EnsureAllowedAsync(request.Url, egress, cancellationToken);
        if (request.Purpose is not FetchPurpose.Page) return;

        var access = new RobotsAccess(egress, request.SkipTls);
        var verdict = await robots.CheckAsync(request.Url, access, cancellationToken);
        verdict.ThrowIfDenied();
    }

    private async Task TryAsync(Climb climb, FetchRung rung)
    {
        var report = await AttemptAsync(climb, rung);
        climb.Add(report);
        if (!IsWorthRepeating(report, climb.Deadline)) return;

        // The gate is closed for as long as the site asked, so this one waits by itself
        climb.Add(await AttemptAsync(climb, rung));
    }

    private async Task<AttemptReport> AttemptAsync(Climb climb, FetchRung rung)
    {
        var request = climb.Request;
        var time = TimeFor(climb, rung);
        using var limit = new Deadline(time, clock, climb.Deadline.Token);
        using var activity = FetchingTelemetry.StartAttempt(rung, request.Url);
        var start = clock.Now;

        try
        {
            var page = await rungs.Of(rung).FetchAsync(request, climb.EgressOf(rung), limit.Token);
            return Finish(Judged(request, page));
        }
        catch (DownloadStartedException exception)
        {
            var refusal = await FollowAsync(climb, exception, climb.EgressOf(rung));
            var (result, reason) = refusal is null
                ? (StepResult.Download, exception.Message)
                : (StepResult.Final, refusal.Error.Message);

            return Finish(Failed(result, reason, refusal));
        }
        catch (FlintException exception)
        {
            return Finish(Failed(StepResults.Of(rung, exception), exception.Error.Message, exception));
        }
        catch (OperationCanceledException exception) when (limit.HasPassed || climb.Deadline.HasPassed)
        {
            var isLast = climb.Deadline.HasPassed;
            var error = TimedOut(isLast ? climb.Request.Timeout : time);
            return Finish(Failed(StepResult.TimedOut, error.Message, new FlintException(error, exception)));
        }

        AttemptReport Failed(StepResult result, string reason, FlintException? failure) =>
            new(new LadderStep(rung, result), AttemptWith(AttemptOutcome.Failed, reason, null), null, failure);

        AttemptReport Judged(FetchRequest asked, FetchedPage page)
        {
            // Only a page is judged; a robots.txt or a sitemap is whatever the site sent
            var verdict = asked.Purpose is FetchPurpose.Page
                ? PageJudge.Judge(page)
                : PageVerdict.Ok;

            var attempt = AttemptWith(verdict.Outcome, verdict.Reason, page.StatusCode);
            return new AttemptReport(new LadderStep(rung, StepResults.Of(page, verdict)), attempt, page, null);
        }

        FetchAttempt AttemptWith(AttemptOutcome outcome, string? reason, int? status) =>
            new(rung, outcome, reason, status, clock.Since(start));

        AttemptReport Finish(AttemptReport report)
        {
            FetchingTelemetry.Record(activity, report.Attempt);
            return report;
        }
    }

    private TimeSpan TimeFor(Climb climb, FetchRung rung)
    {
        var remaining = climb.Deadline.Remaining;
        var isShared = rung is FetchRung.Http or FetchRung.ProxyHttp
            && remaining * (1 - ShareOfHttp) >= LadderPlanner.LeastTime
            && LadderPlanner.CanGoOnAfter(climb.Situation(rungs.HasBrowser), rung);

        return isShared
            ? remaining * ShareOfHttp
            : remaining;
    }

    // The file may be on another site than the page that led to it, which can be off limits
    private async Task<FlintException?> FollowAsync(Climb climb, DownloadStartedException download, Egress egress)
    {
        var request = climb.Request;
        var next = request with
        {
            Url = download.Url,
            Headers = RequestHeaders.ForDownload(request, download.Url, download.Cookies)
        };

        try
        {
            if (Origins.Of(next.Url) != Origins.Of(request.Url))
                await EnsureAllowedAsync(next, egress, climb.Deadline.Token);

            climb.ContinueWith(next);
            return null;
        }
        catch (FlintException refusal)
        {
            return refusal;
        }
    }

    private bool IsWorthRepeating(AttemptReport report, Deadline deadline) =>
        report is { Step.Rung: FetchRung.Http or FetchRung.ProxyHttp, Page: { StatusCode: 429 } page }
        && retryAfter.Read(page.Headers) is { } wait
        && wait <= LongestRetryWait
        && wait < deadline.Remaining;

    // The page is there already, whatever becomes of the note about its host
    private async Task LearnAsync(Climb climb)
    {
        // The last attempt may have used up the time of the fetch
        using var limit = new Deadline(LongestNote, clock, CancellationToken.None);

        try
        {
            await profiles.LearnAsync(climb.OriginalUrl, climb.Memory, climb.Steps, limit.Token);
        }
        catch (Exception exception)
        {
            LogNotLearned(climb.OriginalUrl.IdnHost, exception);
        }
    }

    private static FlintError TimedOut(TimeSpan limit) =>
        new(ErrorCode.Timeout, $"The page did not arrive within {limit.TotalSeconds:0.#} seconds");

    [LoggerMessage(Level = LogLevel.Warning, Message = "What {Host} needs could not be noted")]
    private partial void LogNotLearned(string host, Exception exception);
}
