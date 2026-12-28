using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Fetch.Verdicts;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies.Selection;

namespace Crawlstone.Engine.Fetch.Ladder;

// Reads the result of an attempt from its page or its failure
internal static class StepResults
{
    public static StepResult Of(FetchedPage page, PageVerdict verdict) =>
        verdict.State switch
        {
            PageState.Ok => StepResult.Ok,
            PageState.NeedsScript => StepResult.NeedsScript,
            PageState.Unfinished => StepResult.Unfinished,
            PageState.MayNeedScript => StepResult.MayNeedScript,
            PageState.Empty => IsPage(page) ? StepResult.Empty : StepResult.EmptyFile,
            PageState.Blocked => IsPage(page) ? StepResult.Blocked : StepResult.BlockedFile,
            _ => throw new InvalidOperationException($"No result for {verdict.State}")
        };

    public static StepResult Of(FetchRung rung, CrawlstoneException failure)
    {
        var isBrowser = rung is FetchRung.Browser or FetchRung.ProxyBrowser;
        if (isBrowser && failure.Error.Code is ErrorCode.Internal) return StepResult.NoBrowser;

        if (failure.Error.Code is ErrorCode.Timeout) return StepResult.TimedOut;

        if (NetworkFailures.IsLikelyOfProxy(failure) && IsProxied(rung)) return StepResult.ProxyDown;

        return NetworkFailures.StageOf(failure) switch
        {
            FailureStage.Final => StepResult.Final,
            FailureStage.Broken => StepResult.Broken,
            FailureStage.Unreachable => StepResult.Unreachable,
            var stage => throw new InvalidOperationException($"No result for {stage}")
        };
    }

    // What an attempt says about its proxy, or null when it says nothing yet
    public static ProxyOutcome? OutcomeOf(AttemptReport report) =>
        report.Step.Result switch
        {
            StepResult.Ok or StepResult.Empty or StepResult.EmptyFile or StepResult.Unfinished => ProxyOutcome.Worked,
            StepResult.NeedsScript or StepResult.MayNeedScript or StepResult.Download => ProxyOutcome.Worked,
            StepResult.Unreachable or StepResult.Broken or StepResult.TimedOut => ProxyOutcome.SiteUnreachable,
            StepResult.ProxyDown when Has(report, ProxyFault.WrongPassword) => ProxyOutcome.WrongPassword,
            StepResult.ProxyDown when Has(report, ProxyFault.Suspect) => ProxyOutcome.Suspect,
            StepResult.ProxyDown => ProxyOutcome.Unreachable,
            _ => null
        };

    private static bool Has(AttemptReport report, ProxyFault fault) =>
        report.Failure is { } failure && NetworkFailures.FaultOf(failure) == fault;

    private static bool IsProxied(FetchRung rung) => rung is FetchRung.ProxyHttp or FetchRung.ProxyBrowser;

    // Without a type it may be one; a 204 says that there is nothing to show
    private static bool IsPage(FetchedPage page) =>
        page.StatusCode is not (204 or 205)
        && (MediaTypes.Of(page.ContentType) is null || MediaTypes.IsHtml(page.ContentType));
}
