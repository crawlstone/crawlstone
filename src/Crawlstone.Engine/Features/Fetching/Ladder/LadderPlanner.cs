namespace Crawlstone.Engine.Features.Fetching.Ladder;

/// <summary>
/// Chooses the way a page is fetched, from the cheapest up (docs/plan/20-fetch-engine.md §2). It goes on only where
/// another way can change the answer.
/// </summary>
internal static class LadderPlanner
{
    // Less brings no page from another rung
    public static readonly TimeSpan LeastTime = TimeSpan.FromSeconds(3);

    // More than that dead in a row and the pool is down, not a proxy
    private const int MostDeadProxies = 3;

    // Proxies that work, but don't get the page either
    private const int MostProxies = 2;

    /// <summary>The next rung, or null when nothing further can help or is allowed.</summary>
    public static FetchRung? Next(LadderSituation situation)
    {
        if (situation.Request.Progress.HasBegun) return null;

        var next = situation.Steps.Count == 0
            ? Start(situation)
            : After(situation, situation.Steps[^1]);

        return next is { } rung && IsAllowed(situation, rung)
            ? rung
            : null;
    }

    /// <summary>Whether another rung could follow if this one, chosen but not tried yet, broke off.</summary>
    public static bool CanGoOnAfter(LadderSituation situation, FetchRung rung) =>
        Next(situation with { Steps = [.. situation.Steps, new LadderStep(rung, StepResult.Broken)] }) is not null;

    private static FetchRung? Start(LadderSituation situation)
    {
        var request = situation.Request;
        if (request.Purpose is not FetchPurpose.Page) return Direct(FetchRung.Http);
        if (request.Needs.RequiresBrowser) return Direct(FetchRung.Browser);
        if (request.Needs.Mode is BrowserMode.Never) return Direct(FetchRung.Http);

        // What helped before may be switched off since, or not wanted for this page
        return situation.Remembered is { } remembered && IsAllowed(situation, remembered)
            ? Direct(remembered)
            : Direct(FetchRung.Http);

        FetchRung Direct(FetchRung rung) => request.Proxy is ProxyUse.Always ? Proxied(rung) : rung;
    }

    private static FetchRung? After(LadderSituation situation, LadderStep last)
    {
        if (last.Result is StepResult.Ok or StepResult.Final or StepResult.EmptyFile) return null;
        if (last.Result is StepResult.ProxyDown) return AfterDeadProxy(situation, last.Rung);
        if (situation.Request.Purpose is not FetchPurpose.Page) return null;

        return last.Rung switch
        {
            FetchRung.Http => AfterHttp(situation, last.Result),
            FetchRung.Browser => AfterBrowser(situation, last.Result),
            FetchRung.ProxyHttp => AfterProxyHttp(situation, last.Result),
            FetchRung.ProxyBrowser => AfterProxyBrowser(situation, last.Result),
            _ => throw new InvalidOperationException($"No step after {last.Rung}")
        };
    }

    // The next proxy takes the same rung, as if this one had not been there
    private static FetchRung? AfterDeadProxy(LadderSituation situation, FetchRung rung)
    {
        var dead = situation.Steps.Count(step => step.Result is StepResult.ProxyDown);
        if (dead < MostDeadProxies && IsAllowed(situation, rung)) return rung;

        // A page that only remembered to start with a proxy has not asked the site yet
        return HasTried(situation, FetchRung.Http) || HasTried(situation, FetchRung.Browser)
            ? null
            : FetchRung.Http;
    }

    private static FetchRung? AfterHttp(LadderSituation situation, StepResult result) =>
        result switch
        {
            StepResult.BlockedFile or StepResult.Unreachable => FetchRung.ProxyHttp,

            // A browser had its turn, or can have none
            StepResult.Blocked or StepResult.Broken or StepResult.TimedOut when !CanTryBrowser(situation) =>
                FetchRung.ProxyHttp,

            _ when CanTryBrowser(situation) => FetchRung.Browser,
            _ => null
        };

    private static FetchRung? AfterBrowser(LadderSituation situation, StepResult result) =>
        result switch
        {
            // Without a proxy the page's cookies may still open what was closed before
            StepResult.Download when WasBlocked(situation, FetchRung.Http) && situation.HasProxy =>
                FetchRung.ProxyHttp,

            StepResult.Download => FetchRung.Http,
            StepResult.NoBrowser => WithoutBrowser(situation, FetchRung.Http),
            StepResult.Blocked or StepResult.BlockedFile => FetchRung.ProxyBrowser,
            StepResult.Broken or StepResult.TimedOut or StepResult.Unreachable => FetchRung.ProxyBrowser,
            _ => null
        };

    // Mostly for a request that wants a proxy from the start
    private static FetchRung? AfterProxyHttp(LadderSituation situation, StepResult result)
    {
        // The proxy may be what the site keeps out, or has a rule against the site
        if (result is StepResult.BlockedFile or StepResult.Unreachable)
            return Count(situation, FetchRung.ProxyHttp) < MostProxies ? FetchRung.ProxyHttp : null;

        return HasTried(situation, FetchRung.Browser) || HasTried(situation, FetchRung.ProxyBrowser)
            ? null
            : FetchRung.ProxyBrowser;
    }

    private static FetchRung? AfterProxyBrowser(LadderSituation situation, StepResult result) =>
        result switch
        {
            StepResult.Download => HasTried(situation, FetchRung.ProxyHttp) ? null : FetchRung.ProxyHttp,
            StepResult.NoBrowser => WithoutBrowser(situation, FetchRung.ProxyHttp),
            StepResult.Empty or StepResult.NeedsScript or StepResult.MayNeedScript or StepResult.Unfinished => null,
            _ => Count(situation, FetchRung.ProxyBrowser) < MostProxies ? FetchRung.ProxyBrowser : null
        };

    // Better a failure than a page that silently lacks what was asked for
    private static FetchRung? WithoutBrowser(LadderSituation situation, FetchRung instead) =>
        situation.Request.Needs.RequiresBrowser || HasTried(situation, instead)
            ? null
            : instead;

    private static bool IsAllowed(LadderSituation situation, FetchRung rung)
    {
        var (request, steps) = (situation.Request, situation.Steps);
        var isProxied = rung is FetchRung.ProxyHttp or FetchRung.ProxyBrowser;
        var isBrowser = rung is FetchRung.Browser or FetchRung.ProxyBrowser;

        if (steps.Count > 0 && situation.Remaining < LeastTime) return false;
        if (isProxied) return situation.HasProxy && request.Proxy is not ProxyUse.Never && IsBrowserFine();

        return request.Proxy is not ProxyUse.Always && IsBrowserFine();

        // Only a page that needs a browser overrules a caller that wants none
        bool IsBrowserFine() =>
            !isBrowser
            || (situation.HasBrowser && (request.Needs.Mode is not BrowserMode.Never || request.Needs.RequiresBrowser));
    }

    private static bool CanTryBrowser(LadderSituation situation) =>
        !HasTried(situation, FetchRung.Browser) && IsAllowed(situation, FetchRung.Browser);

    private static FetchRung Proxied(FetchRung rung) =>
        rung is FetchRung.Browser or FetchRung.ProxyBrowser
            ? FetchRung.ProxyBrowser
            : FetchRung.ProxyHttp;

    private static bool WasBlocked(LadderSituation situation, FetchRung rung) =>
        situation.Steps.Any(step => step.Rung == rung && step.Result is StepResult.Blocked or StepResult.BlockedFile);

    private static bool HasTried(LadderSituation situation, FetchRung rung) => Count(situation, rung) > 0;

    private static int Count(LadderSituation situation, FetchRung rung) =>
        situation.Steps.Count(step => step.Rung == rung && step.Result is not StepResult.ProxyDown);
}
