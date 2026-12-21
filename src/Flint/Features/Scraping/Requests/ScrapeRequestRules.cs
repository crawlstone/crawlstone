using Flint.Features.Content;
using Flint.Features.Fetching;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Scraping.Requests;

/// <summary>What a request may ask for; the refusal names every field that breaks a rule.</summary>
internal static class ScrapeRequestRules
{
    private const int MaxUrlLength = 4_096;

    private const int MinTimeoutMs = 1_000;

    private const int MaxTimeoutMs = 300_000;

    private const int MaxActions = 50;

    private const int MaxWaitMs = 60_000;

    public static void Check(ScrapeRequest request)
    {
        // An address Flint never visits is no typo in a field
        if (request.Url.IsAbsoluteUri && !TargetUrl.IsWeb(request.Url))
            throw new FlintException(new FlintError(
                ErrorCode.BlockedAddress, "Only http and https addresses can be scraped."));

        Refuse(
            ("url", ProblemOf(request.Url)),
            ("formats", FormatRules.ProblemOf(request.Formats)),
            ("content.include", SelectorRules.ProblemOf(request.Content.Include)),
            ("content.exclude", SelectorRules.ProblemOf(request.Content.Exclude)),
            ("browser.mode", ModeProblemOf(request)),
            ("browser.waitForMs", request.Browser.WaitForMs < 0 ? "The wait can't be negative." : null),
            ("browser.waitForSelector", SelectorRules.ProblemOf(request.Browser.WaitForSelector)),
            ("browser.actions", ProblemOf(request.Browser)),
            ("request.headers", HeaderRules.ProblemOf(request.Request.Headers)),
            ("request.timeoutMs", TimeoutProblemOf(request.Request.TimeoutMs)),
            ("request.country", LocaleRules.CountryProblemOf(request.Request.Country)),
            ("request.languages", LocaleRules.LanguagesProblemOf(request.Request.Languages)),
            ("cache.maxAgeMs", AgeProblemOf(request.Cache.MaxAgeMs)),
            ("cache.minAgeMs", AgeProblemOf(request.Cache.MinAgeMs)),
            ("documents.maxPages", ProblemOf(request.Documents))
        );
    }

    private static void Refuse(params (string Field, string? Problem)[] checks)
    {
        var broken = checks
            .Where(check => check.Problem is not null)
            .ToDictionary(check => check.Field, check => new[] { check.Problem! });
        if (broken.Count == 0) return;

        var first = broken.Values.First()[0];
        throw new FlintException(new FlintError(ErrorCode.InvalidRequest, first)
        {
            Details = broken
        });
    }

    private static string? ProblemOf(Uri url) =>
        url switch
        {
            { IsAbsoluteUri: false } => "The URL is not a web address.",
            { AbsoluteUri.Length: > MaxUrlLength } => $"The URL can have up to {MaxUrlLength} characters.",
            { UserInfo.Length: > 0 } => "The URL can't hold a user name or password. Send an Authorization header.",
            _ => null
        };

    private static string? ModeProblemOf(ScrapeRequest request)
    {
        var browser = request.Browser;
        var needsBrowser = browser.WaitForMs > 0
            || browser.WaitForSelector is not null
            || browser.Actions.Count > 0
            || request.Formats.OfType<ScreenshotFormat>().Any();

        return browser.Mode is BrowserMode.Never && needsBrowser
            ? "Waits, actions and screenshots need the browser, which `never` turns off."
            : null;
    }

    private static string? ProblemOf(BrowserOptions browser)
    {
        if (browser.Actions.Count > MaxActions) return $"A request can have up to {MaxActions} actions.";
        if (browser.Actions.Any(action => action is null)) return "An action can't be null.";

        var waits = browser.Actions
            .OfType<WaitAction>()
            .Select(action => (long)(action.Milliseconds ?? 0))
            .ToList();
        if (waits.Any(wait => wait < 0)) return "A wait can't be negative.";

        return waits.Sum() + browser.WaitForMs > MaxWaitMs
            ? $"All waits together, `waitForMs` included, can take up to {MaxWaitMs / 1_000} seconds."
            : null;
    }

    private static string? TimeoutProblemOf(int milliseconds) =>
        milliseconds is < MinTimeoutMs or > MaxTimeoutMs
            ? $"The timeout must be between {MinTimeoutMs} and {MaxTimeoutMs} milliseconds."
            : null;

    private static string? AgeProblemOf(long? milliseconds) =>
        milliseconds < 0
            ? "An age can't be negative."
            : null;

    private static string? ProblemOf(DocumentOptions documents) =>
        documents.MaxPages < 1
            ? "At least one page must be read."
            : null;
}
