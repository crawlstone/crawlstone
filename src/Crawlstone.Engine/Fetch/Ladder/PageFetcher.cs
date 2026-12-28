using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Fetch.Robots;
using Crawlstone.Engine.Fetch.Verdicts;
using Crawlstone.Engine.Fetch.Visits;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies.Selection;

namespace Crawlstone.Engine.Fetch.Ladder;

// Fetches a page over the cheapest rung that gets it, and climbs where a dearer one can help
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
        using var deadline = new Deadline(request.Timeout, clock, cancellationToken);

        try
        {
            return await ClimbAsync(request, deadline);
        }
        catch (OperationCanceledException exception) when (deadline.HasPassed)
        {
            throw new CrawlstoneException(TimedOut(request.Timeout), exception);
        }
    }

    private async Task<FetchOutcome> ClimbAsync(FetchRequest asked, Deadline deadline)
    {
        var request = asked with
        {
            Proxy = proxies.UseFor(asked.Proxy)
        };

        var isRemembered = CanRemember(request);
        var memory = isRemembered
            ? await profiles.FindAsync(request.Url, deadline.Token)
            : HostMemory.None;

        var climb = new Climb(request, memory, deadline);

        try
        {
            await PickProxyAsync(climb);
            if (NextRung(climb) is null) throw Unavailable(asked, request);

            await GoUpAsync(climb);
        }
        catch (CrawlstoneException refusal) when (climb.Attempts.Count > 0)
        {
            throw new FetchException(refusal, climb.Attempts);
        }
        catch (OperationCanceledException exception) when (deadline.HasPassed && climb.Attempts.Count > 0)
        {
            throw new FetchException(new CrawlstoneException(TimedOut(request.Timeout), exception), climb.Attempts);
        }

        await ReportRefusalsAsync(climb);
        if (isRemembered) await LearnAsync(climb);
        return climb.Finish();
    }

    private async Task GoUpAsync(Climb climb)
    {
        for (var rung = await EnterAsync(climb); rung is not null; rung = NextRung(climb))
        {
            if (climb.Steps is [.., var last] && last.Rung < rung) FetchTelemetry.RecordEscalation(last);
            await TryAsync(climb, rung.Value);
            await PickProxyAsync(climb);
        }
    }

    // Whether the host needs a browser or a proxy shows only where the request leaves both open
    private static bool CanRemember(FetchRequest request) =>
        request is { Purpose: FetchPurpose.Page, Proxy: not ProxyUse.Always, Needs.Mode: BrowserMode.Auto }
        && !request.Needs.RequiresBrowser;

    // Either the caller or the settings want a proxy, and only the caller can ask for something else
    private static CrawlstoneException Unavailable(FetchRequest asked, FetchRequest request)
    {
        var error = (asked.Proxy, request.Proxy) switch
        {
            (ProxyUse.Always, _) =>
                new CrawlstoneError(ErrorCode.InvalidRequest, "This request asks for a proxy, and none is available"),

            (_, ProxyUse.Always) =>
                new CrawlstoneError(
                    ErrorCode.Unprocessable, "Every page has to go through a proxy, and none is available"),

            _ => new CrawlstoneError(ErrorCode.Unprocessable, "This request needs a browser, and none is available")
        };

        return new CrawlstoneException(error);
    }

    private FetchRung? NextRung(Climb climb) => LadderPlanner.Next(climb.Situation(rungs.HasBrowser));

    private async Task PickProxyAsync(Climb climb)
    {
        if (climb.Request.Proxy is ProxyUse.Never || climb.HasProxy || climb.Request.Progress.HasBegun) return;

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

    // The first rung that gets to the site and may ask for the page, or null when no proxy gets there
    private async Task<FetchRung?> EnterAsync(Climb climb)
    {
        for (var next = NextRung(climb); next is { } rung; next = NextRung(climb))
        {
            if (await CanStartAsync(climb, rung)) return rung;
            await PickProxyAsync(climb);
        }

        return null;
    }

    // A proxy that is down fails on robots.txt already, and must not stand for the site
    private async Task<bool> CanStartAsync(Climb climb, FetchRung rung)
    {
        var egress = climb.EgressOf(rung);
        var start = clock.Now;

        try
        {
            await EnsureAllowedAsync(climb.Request, egress, climb.Deadline.Token);
            return true;
        }
        catch (CrawlstoneException exception) when (egress.Proxy is not null && IsUnreachable(exception))
        {
            var step = new LadderStep(rung, StepResults.Of(rung, exception));
            var attempt = new FetchAttempt(
                rung, AttemptOutcome.Failed, exception.Error.Message, null, clock.Since(start));

            await AddAsync(climb, new AttemptReport(step, attempt, null, exception));
            return false;
        }
    }

    private static bool IsUnreachable(CrawlstoneException exception) =>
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
        await AddAsync(climb, report);
        if (!IsWorthRepeating(report, climb.Deadline)) return;

        // The gate is closed for as long as the site asked, so this one waits by itself
        await AddAsync(climb, await AttemptAsync(climb, rung));
    }

    private async Task AddAsync(Climb climb, AttemptReport report)
    {
        var proxy = climb.EgressOf(report.Step.Rung).Proxy;
        climb.Add(report);

        if (proxy is null || StepResults.OutcomeOf(report) is not { } outcome) return;
        await ReportAsync(proxy, climb.Request.Url, outcome, report.Failure?.Error.Message);
    }

    // Told at the end: a browser may pass through the proxy where a plain request did not
    private async Task ReportRefusalsAsync(Climb climb)
    {
        foreach (var (proxy, url) in climb.RefusedProxies)
        {
            await ReportAsync(proxy, url, ProxyOutcome.Blocked, null);
        }
    }

    // What a proxy did is worth a note even when the page has no time left
    private async Task ReportAsync(EgressProxy proxy, Uri url, ProxyOutcome outcome, string? error)
    {
        using var limit = new Deadline(LongestNote, clock, CancellationToken.None);
        await proxies.ReportAsync(proxy, url, outcome, error, limit.Token);
    }

    private async Task<AttemptReport> AttemptAsync(Climb climb, FetchRung rung)
    {
        var request = climb.Request;
        var remaining = climb.Deadline.Remaining;
        var isShared = LeavesTimeToOthers(climb, rung, remaining);
        var time = isShared ? remaining * ShareOfHttp : remaining;
        using var limit = new Deadline(time, clock, climb.Deadline.Token);
        using var activity = FetchTelemetry.StartAttempt(rung, request.Url);
        using var use = climb.EgressOf(rung).Proxy is { } proxy ? proxies.Enter(proxy) : null;
        var start = clock.Now;

        try
        {
            var timed = request with { Timeout = time };
            var page = await rungs.Of(rung).FetchAsync(timed, climb.EgressOf(rung), limit.Token);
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
        catch (CrawlstoneException exception)
        {
            return Finish(Failed(StepResults.Of(rung, exception), exception.Error.Message, exception));
        }
        catch (OperationCanceledException exception) when (limit.HasPassed || climb.Deadline.HasPassed)
        {
            // With all the time that was left, the attempt's timer can end a moment before the fetch's
            var isOwnLimit = isShared && !climb.Deadline.HasPassed;
            var error = TimedOut(isOwnLimit ? time : request.Timeout);
            return Finish(Failed(StepResult.TimedOut, error.Message, new CrawlstoneException(error, exception)));
        }

        AttemptReport Failed(StepResult result, string reason, CrawlstoneException? failure) =>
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
            FetchTelemetry.Record(activity, report.Attempt);
            return report;
        }
    }

    private bool LeavesTimeToOthers(Climb climb, FetchRung rung, TimeSpan remaining) =>
        rung is FetchRung.Http or FetchRung.ProxyHttp
        && remaining * (1 - ShareOfHttp) >= LadderPlanner.LeastTime
        && LadderPlanner.CanGoOnAfter(climb.Situation(rungs.HasBrowser), rung);

    // The file may be on another site than the page that led to it, which can be off limits
    private async Task<CrawlstoneException?> FollowAsync(Climb climb, DownloadStartedException download, Egress egress)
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
        catch (CrawlstoneException refusal)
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
            LogNotLearned(exception);
        }
    }

    private static CrawlstoneError TimedOut(TimeSpan limit) =>
        new(ErrorCode.Timeout, $"The page did not arrive within {limit.TotalSeconds:0.#} seconds");

    [LoggerMessage(Level = LogLevel.Warning, Message = "What a host needs could not be noted")]
    private partial void LogNotLearned(Exception exception);
}
