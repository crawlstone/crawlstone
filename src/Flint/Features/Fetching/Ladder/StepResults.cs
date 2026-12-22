using Flint.Features.Fetching.Http;
using Flint.Features.Fetching.Judging;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching.Ladder;

/// <summary>Reads the result of an attempt from its page or its failure.</summary>
internal static class StepResults
{
    public static StepResult Of(FetchedPage page, PageVerdict verdict) =>
        verdict.State switch
        {
            PageState.Ok => StepResult.Ok,
            PageState.NeedsScript => StepResult.NeedsScript,
            PageState.Empty => IsPage(page) ? StepResult.Empty : StepResult.EmptyFile,
            PageState.Blocked => IsPage(page) ? StepResult.Blocked : StepResult.BlockedFile,
            _ => throw new InvalidOperationException($"No result for {verdict.State}")
        };

    public static StepResult Of(FetchRung rung, FlintException failure)
    {
        var isBrowser = rung is FetchRung.Browser or FetchRung.ProxyBrowser;
        if (isBrowser && failure.Error.Code is ErrorCode.Internal) return StepResult.NoBrowser;

        if (failure.Error.Code is ErrorCode.Timeout) return StepResult.TimedOut;

        if (NetworkFailures.IsOfProxy(failure) && IsProxied(rung)) return StepResult.ProxyDown;

        return NetworkFailures.StageOf(failure) switch
        {
            FailureStage.Final => StepResult.Final,
            FailureStage.Broken => StepResult.Broken,
            FailureStage.Unreachable => StepResult.Unreachable,
            var stage => throw new InvalidOperationException($"No result for {stage}")
        };
    }

    private static bool IsProxied(FetchRung rung) => rung is FetchRung.ProxyHttp or FetchRung.ProxyBrowser;

    // Without a type it may be one; a 204 says that there is nothing to show
    private static bool IsPage(FetchedPage page) =>
        page.StatusCode is not (204 or 205)
        && (MediaTypes.Of(page.ContentType) is null || MediaTypes.IsHtml(page.ContentType));
}
