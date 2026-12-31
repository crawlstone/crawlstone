using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Fetch.Verdicts;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies.Selection;

namespace Crawlstone.Engine.Fetch.Ladder;

// One fetch on its way up: what was tried, what came of it and what is asked for next
internal sealed class Climb(FetchRequest original, HostMemory memory, Deadline deadline)
{
    private const string Refused = "The site refused automated access.";

    private const string Consent = "The site showed its consent page instead of the page asked for.";

    private const string Empty = "The page shows no text and no image.";

    private const string NoScript = "The page is filled by its script, which did not run.";

    private const string MayLackParts = "Parts of the page may be missing, since its script did not run.";

    private const string Unfinished =
        "The page still waited for its script when it was read, so its content may be missing.";

    private const string NoPicture = "The address holds a file, so there is no screenshot.";

    private const string NoActions = "The address holds a file, so no action ran.";

    private readonly List<LadderStep> _steps = [];

    private readonly List<FetchAttempt> _attempts = [];

    private readonly List<EgressProxy> _triedProxies = [];

    private readonly List<(EgressProxy Proxy, Uri Url)> _refusedProxies = [];

    private (FetchedPage Page, LadderStep Step, EgressProxy? Proxy)? _best;

    private CrawlstoneException? _failure;

    private FetchRequest? _next;

    // The page to ask for; another address once the first one led to a file
    public FetchRequest Request => _next ?? original;

    public Uri OriginalUrl => original.Url;

    public HostMemory Memory => memory;

    public Deadline Deadline => deadline;

    public IReadOnlyList<LadderStep> Steps => _steps;

    public IReadOnlyList<FetchAttempt> Attempts => _attempts;

    public IReadOnlyList<EgressProxy> TriedProxies => _triedProxies;

    // The proxy the next proxied attempt takes, the same one until it did not help
    public EgressProxy? Proxy { get; set; }

    // The proxies a site turned away, and which no later attempt got through
    public IReadOnlyList<(EgressProxy Proxy, Uri Url)> RefusedProxies => _refusedProxies;

    // Whether that proxy can still help this page
    public bool HasProxy => Proxy is not null && !_triedProxies.Contains(Proxy);

    public Egress EgressOf(FetchRung rung) =>
        rung is FetchRung.ProxyHttp or FetchRung.ProxyBrowser
            ? Egress.Through(Proxy ?? throw new InvalidOperationException($"{rung} without a proxy"))
            : Egress.Direct;

    public LadderSituation Situation(bool hasBrowser) =>
        new(Request, hasBrowser, HasProxy)
        {
            Steps = _steps,
            Remembered = memory.Start,
            Remaining = deadline.Remaining
        };

    public void Add(AttemptReport report)
    {
        _steps.Add(report.Step);
        _attempts.Add(report.Attempt);

        var proxy = EgressOf(report.Step.Rung).Proxy;
        if (proxy is not null) NoteRefusal(proxy, report);

        // A browser that isn't there says nothing about the site
        if (_failure is null || report.Step.Result is not StepResult.NoBrowser) _failure = report.Failure ?? _failure;
        if (IsProxySpent(report.Step)) SkipProxy();
        if (report.Page is { } page && Rank(report.Step) >= Rank(_best?.Step)) _best = (page, report.Step, proxy);
    }

    private void NoteRefusal(EgressProxy proxy, AttemptReport report)
    {
        var use = (proxy, Request.Url);
        var isRefused = report.Step.Result is StepResult.Blocked or StepResult.BlockedFile;

        if (isRefused && !_refusedProxies.Contains(use)) _refusedProxies.Add(use);
        if (StepResults.OutcomeOf(report) is ProxyOutcome.Worked) _refusedProxies.Remove(use);
    }

    // A browser may still pass where a plain request through the same proxy was refused
    private static bool IsProxySpent(LadderStep step) =>
        step switch
        {
            { Rung: FetchRung.ProxyHttp } => step.Result
                is StepResult.BlockedFile or StepResult.Unreachable or StepResult.ProxyDown,
            { Rung: FetchRung.ProxyBrowser } => step.Result
                is StepResult.Blocked or StepResult.BlockedFile
                or StepResult.Unreachable or StepResult.Broken or StepResult.TimedOut or StepResult.ProxyDown,
            _ => false
        };

    // Keeps this page from the proxy of the last attempt
    public void SkipProxy() => _triedProxies.Add(Proxy!);

    public void ContinueWith(FetchRequest next) => _next = next;

    // The best page there is, or the last failure as a `FetchException`
    public FetchOutcome Finish()
    {
        if (_best is not var (page, step, proxy)) throw new FetchException(_failure ?? UnreadFile(), _attempts);

        string[] ofContent = [.. WarningsAboutContent(page, step), .. WarningsAboutCountry(proxy)];

        return new FetchOutcome(page with { RequestedUrl = original.Url }, step.Rung, _attempts)
        {
            ContentWarnings = ofContent,
            Warnings = [.. page.Warnings, .. ofContent, .. WarningsAboutExtras(page)]
        };
    }

    // The browser found it, and nothing followed that could read it
    private CrawlstoneException UnreadFile() =>
        deadline.Remaining < LadderPlanner.LeastTime
            ? new(new CrawlstoneError(ErrorCode.Timeout, "The address holds a file, and no time was left to read it"))
            : new(new CrawlstoneError(ErrorCode.Unprocessable, "The address holds a file, which could not be read"));

    // The shell of an app says more than nothing, and that more than a refusal
    private static int Rank(LadderStep? step) =>
        step?.Result switch
        {
            StepResult.Ok => 4,
            StepResult.NeedsScript or StepResult.MayNeedScript or StepResult.Unfinished => 3,
            StepResult.Empty or StepResult.EmptyFile => 2,
            StepResult.Blocked or StepResult.BlockedFile => 1,
            _ => 0
        };

    private IEnumerable<string> WarningsAboutContent(FetchedPage page, LadderStep step)
    {
        // Its dialog often is a frame of another site, so the page itself may look empty
        var mayBeConsent = step.Result is StepResult.Ok or StepResult.Empty or StepResult.Unfinished;
        if (mayBeConsent && PageJudge.IsConsent(original.Url, page))
        {
            yield return Consent;
            yield break;
        }

        if (step.Result is StepResult.Blocked or StepResult.BlockedFile) yield return Refused;
        if (step.Result is StepResult.Unfinished) yield return Unfinished;
        if (step.Result is StepResult.NeedsScript) yield return NoScript;
        if (step.Result is StepResult.MayNeedScript) yield return MayLackParts;
        if (step.Result is StepResult.Empty) yield return Empty;
    }

    // The cache keeps a page per country asked for, so its next reader needs the warning as well
    private IEnumerable<string> WarningsAboutCountry(EgressProxy? proxy)
    {
        if (original.Country is not { } wished) yield break;

        var country = wished.ToUpperInvariant();

        if (proxy is null)
        {
            yield return $"The page came from the server's own address, as no proxy in {country} was used.";
            yield break;
        }

        if (wished.Equals(proxy.Country, StringComparison.OrdinalIgnoreCase)) yield break;

        var used = proxy.Country is { } other
            ? $"a proxy in {other.ToUpperInvariant()}"
            : "a proxy whose country isn't known";
        yield return $"The page came through {used}, since none in {country} was available.";
    }

    private IEnumerable<string> WarningsAboutExtras(FetchedPage page)
    {
        if (original.Needs.Screenshot is not null && page is { Screenshot: null, ScreenshotProblem: null })
            yield return NoPicture;
        if (original.Needs.Actions.Count > 0 && page.Actions is null) yield return NoActions;
    }
}
