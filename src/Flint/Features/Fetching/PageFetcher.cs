using Flint.Features.Fetching.Http;
using Flint.Features.Fetching.Judging;
using Flint.Features.Fetching.Robots;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching;

/// <summary>Fetches a page over the rungs there are: the HTTP rung, until the ladder brings the others.</summary>
internal sealed class PageFetcher(
    IFetchRung rung, EgressNetwork network, RobotsPolicy robots, RetryAfter retryAfter, NetworkClock clock)
    : IPageFetcher
{
    // A site that asks for more is asked again by the caller, not within this request
    private static readonly TimeSpan LongestRetryWait = TimeSpan.FromSeconds(10);

    public async Task<FetchOutcome> FetchAsync(FetchRequest request, CancellationToken cancellationToken)
    {
        EnsureSupported(request);
        using var deadline = new Deadline(request.Timeout, clock, cancellationToken);

        try
        {
            await EnsureAllowedAsync(request, deadline.Token);
            return await ClimbAsync(request, deadline);
        }
        catch (OperationCanceledException exception) when (deadline.HasPassed)
        {
            throw new FlintException(TimedOut(request), exception);
        }
    }

    // Better than a page that silently lacks what was asked for
    private static void EnsureSupported(FetchRequest request)
    {
        if (request.Needs.RequiresBrowser)
            throw new FlintException(new FlintError(
                ErrorCode.Unprocessable, "This request needs a browser, and none is available"));

        if (request.Proxy is ProxyUse.Always)
            throw new FlintException(new FlintError(
                ErrorCode.Unprocessable, "This request asks for a proxy, and none is available"));
    }

    private async Task EnsureAllowedAsync(FetchRequest request, CancellationToken cancellationToken)
    {
        // Before robots.txt, whose own failure would hide that the address is refused or unknown
        await network.EnsureAllowedAsync(request.Url, Egress.Direct, cancellationToken);
        if (request.Purpose is not FetchPurpose.Page) return;

        var access = new RobotsAccess(Egress.Direct, request.SkipTls);
        var verdict = await robots.CheckAsync(request.Url, access, cancellationToken);
        verdict.ThrowIfDenied();
    }

    private async Task<FetchOutcome> ClimbAsync(FetchRequest request, Deadline deadline)
    {
        var first = await AttemptAsync(request, deadline);
        if (first.Page is null) throw first.Failure!;
        if (!IsWorthRepeating(first.Page, deadline)) return new FetchOutcome(first.Page, rung.Rung, [first.Attempt]);

        // The gate is closed for as long as the site asked, so this one waits by itself
        var second = await AttemptAsync(request, deadline);

        return new FetchOutcome(second.Page ?? first.Page, rung.Rung, [first.Attempt, second.Attempt]);
    }

    private async Task<AttemptResult> AttemptAsync(FetchRequest request, Deadline deadline)
    {
        var start = clock.Now;
        using var activity = FetchingTelemetry.StartAttempt(rung.Rung, request.Url);

        try
        {
            var page = await rung.FetchAsync(request, Egress.Direct, deadline.Token);
            return Finish(AttemptOf(request, page, clock.Since(start)), page, null);
        }
        catch (FlintException exception)
        {
            return Finish(FailedAttempt(exception, clock.Since(start)), null, exception);
        }
        catch (OperationCanceledException exception) when (deadline.HasPassed)
        {
            var failure = new FlintException(TimedOut(request), exception);
            return Finish(FailedAttempt(failure, clock.Since(start)), null, failure);
        }

        AttemptResult Finish(FetchAttempt attempt, FetchedPage? page, FlintException? failure)
        {
            FetchingTelemetry.Record(activity, attempt);
            return new AttemptResult(attempt, page, failure);
        }
    }

    // Only a page is judged; a robots.txt or a sitemap is whatever the site sent
    private FetchAttempt AttemptOf(FetchRequest request, FetchedPage page, TimeSpan duration)
    {
        var verdict = request.Purpose is FetchPurpose.Page
            ? PageJudge.Judge(page)
            : PageVerdict.Ok;

        return new FetchAttempt(rung.Rung, verdict.Outcome, verdict.Reason, page.StatusCode, duration);
    }

    private FetchAttempt FailedAttempt(FlintException exception, TimeSpan duration) =>
        new(rung.Rung, AttemptOutcome.Failed, exception.Error.Message, null, duration);

    private bool IsWorthRepeating(FetchedPage page, Deadline deadline) =>
        page.StatusCode == StatusCodes.Status429TooManyRequests
        && retryAfter.Read(page.Headers) is { } wait
        && wait <= LongestRetryWait
        && wait < deadline.Remaining;

    private static FlintError TimedOut(FetchRequest request) =>
        new(ErrorCode.Timeout, $"The page did not arrive within {request.Timeout.TotalSeconds:0.#} seconds");

    private sealed record AttemptResult(FetchAttempt Attempt, FetchedPage? Page, FlintException? Failure);
}
