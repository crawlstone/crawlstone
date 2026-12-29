using System.Text;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Bounds;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Fetch.Visits;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Fetch.Actions;

// Performs actions in order, each within its own limit, and stops where the page strays from the caller's site
internal sealed class ActionRunner(
    PageVisit visit, PageWay way, LedNavigations navigations, IPage page, PageScripts scripts, ICDPSession session,
    NetworkClock clock, PageLimits limits, ActionProgress progress)
{
    private const int MostQuoted = 100;

    // As Playwright and Chrome put it
    private static readonly string[] BadSelector =
        ["parsing css selector", "parsing selector", "Malformed selector", "not a valid selector"];

    // It finds what Playwright waits for, in open shadow roots too, and leaves the page alone when it does not
    private const string Scroll =
        $$"""
        (selector, direction, unit, pixels) => {
            const find = root => {
                const found = root.querySelector(selector);
                if (found) return found;
                for (const element of root.querySelectorAll('*')) {
                    const inner = element.shadowRoot && find(element.shadowRoot);
                    if (inner) return inner;
                }
                return null;
            };
            const box = selector === '' ? null : find(document);
            if (selector !== '' && !box) return null;
            const across = direction === 'left' || direction === 'right';
            const view = box ?? (across ? document.documentElement : ({{PageScroller.Find}})());
            const sign = direction === 'up' || direction === 'left' ? -1 : 1;
            const far = unit === 'max' ? 1e9
                : unit === 'viewport' ? (across ? view.clientWidth : view.clientHeight)
                : pixels;
            (across ? box ?? window : view).scrollBy({
                left: across ? sign * far : 0, top: across ? 0 : sign * far, behavior: 'instant'
            });
            return [view.scrollLeft, view.scrollTop, view.scrollWidth, view.scrollHeight].join();
        }
        """;

    private readonly List<CapturedImage> _screenshots = [];

    private readonly List<CapturedPage> _scrapes = [];

    private readonly List<ScriptOutput> _outputs = [];

    private readonly List<byte[]> _pdfs = [];

    private readonly List<string> _warnings = [];

    private readonly List<ActionOutcome> _outcomes = [];

    private readonly PagePrinter _printer = new(scripts, session);

    private readonly CallerScript _callerScript = new(page, session, clock)
    {
        Lead = way.Lead,
        Check = visit.Bounds.Check
    };

    private readonly PageInput _input = new(visit, way, navigations, page, scripts, clock);

    // All results together, so that fifty screenshots are not fifty times the limit of one
    private long _bytes;

    public async Task<PerformedActions> RunAsync(
        IReadOnlyList<PageAction> actions, CancellationToken cancellationToken)
    {
        var hadDownload = visit.HasStartedDownload;

        for (var index = 0; index < actions.Count; index++)
        {
            var start = clock.Now;
            var warning = await TryRunAsync(index, actions, cancellationToken);
            _outcomes.Add(OutcomeOf(index, actions[index], warning, clock.Since(start)));

            if (warning is not null)
            {
                _warnings.Add(warning);
                _outcomes.AddRange(Skipped(actions, index + 1, warning));
                break;
            }

            // A refused address leaves the browser on its error page
            visit.EnsureArrived();
            if (!hadDownload && visit.HasStartedDownload)
                throw Failure(index, actions[index], "started a download, which Crawlstone refuses");

            progress.Finish(index + 1, actions.Count);
        }

        visit.Bounds.End();
        visit.Patience.KeepWithin(null);
        visit.Patience.PendingActions = CallerWaits.None;

        var results = new ActionResults
        {
            Screenshots = _screenshots,
            Scrapes = _scrapes,
            Scripts = _outputs,
            Pdfs = _pdfs,
            Outcomes = _outcomes
        };

        return new PerformedActions(results, _warnings);
    }

    // Those that never begin, from this one on
    public static IReadOnlyList<ActionOutcome> Skipped(IReadOnlyList<PageAction> actions, int from, string why) =>
    [
        .. actions
            .Skip(from)
            .Select((action, place) => new ActionOutcome(
                from + place, PageActionConverter.NameOf(action), ActionStatus.Skipped, TimeSpan.Zero, why))
    ];

    private ActionOutcome OutcomeOf(int index, PageAction action, string? warning, TimeSpan duration)
    {
        var status = (warning, visit.Bounds.HasActed) switch
        {
            (null, _) => ActionStatus.Applied,
            (_, true) => ActionStatus.Failed,
            _ => ActionStatus.Skipped
        };

        return new ActionOutcome(index, PageActionConverter.NameOf(action), status, duration, warning);
    }

    // Why it didn't run when the page is on another site by then, for which the action was not meant
    private async Task<string?> TryRunAsync(
        int index, IReadOnlyList<PageAction> actions, CancellationToken cancellationToken)
    {
        visit.Bounds.Begin();
        var name = NameOf(index, actions[index]);
        if (visit.Bounds.HasStrayed) return Refusal(name, PageStrayedException.LeftBySelf);

        progress.Begin(name, index, actions.Count);

        try
        {
            visit.Patience.PendingActions = CallerWaits.From(actions, index);
            await RunWithinLimitAsync(index, actions[index], cancellationToken);
            return null;
        }
        catch (PageStrayedException exception)
        {
            return Refusal(name, exception.Message);
        }
    }

    private string Refusal(string name, string why)
    {
        var what = visit.Bounds.HasActed
            ? "was given up on the way"
            : "did not run";

        return $"{why}, so {name} {what}, and none after it ran. {ActionBounds.Advice}";
    }

    private async Task RunWithinLimitAsync(int index, PageAction action, CancellationToken cancellationToken)
    {
        var time = action is WaitAction { Milliseconds: { } asked }
            ? limits.LongestAction + TimeSpan.FromMilliseconds(asked)
            : limits.LongestAction;

        using var limit = new Deadline(time, clock, cancellationToken);
        visit.Patience.KeepWithin(limit);
        var performing = PerformAsync(index, action, limit.Token);

        try
        {
            await performing.WaitAsync(limit.Token);
        }
        catch (OperationCanceledException) when (limit.HasPassed)
        {
            // The page is on its way to a slow site by itself, where nothing of the action is waited for
            if (visit.Bounds is { IsDone: true, HasStrayed: true }) return;
            if (!visit.Bounds.HasActed && visit.Bounds.HasStrayed) throw new PageStrayedException();

            throw Failure(index, action, TimedOut(action));
        }
        catch (ActionFailedException exception)
        {
            throw Failure(index, action, exception.Message, exception);
        }
        catch (PlaywrightException exception) when (!page.IsClosed)
        {
            throw Translate(index, action, exception);
        }
        finally
        {
            // What still runs is stopped with the page
            _ = performing.ContinueWith(done => done.Exception, TaskScheduler.Default);
        }
    }

    private Task PerformAsync(int index, PageAction action, CancellationToken cancellationToken) =>
        action switch
        {
            WaitAction wait => WaitAsync(wait, cancellationToken),

            ClickAction click => _input.ClickAsync(click, cancellationToken),

            TypeAction type => _input.TypeAsync(type, cancellationToken),

            PressAction press => _input.PressAsync(press, cancellationToken),

            ScrollAction scroll => ScrollAsync(index, scroll, cancellationToken),

            ScreenshotAction shot => ShootAsync(shot, cancellationToken),

            ScrapeAction => ScrapeAsync(),

            ScriptAction script => RunScriptAsync(script, cancellationToken),

            PdfAction pdf => PrintAsync(pdf),

            _ => throw new InvalidOperationException($"No way to perform {action.GetType().Name}")
        };

    private async Task WaitAsync(WaitAction wait, CancellationToken cancellationToken)
    {
        if (wait.Selector is null)
        {
            var time = TimeSpan.FromMilliseconds(wait.Milliseconds ?? 0);
            await Task.Delay(time, clock.Provider, cancellationToken);
            return;
        }

        var options = new LocatorWaitForOptions
        {
            Timeout = 0
        };

        await FirstOf(wait.Selector).WaitForAsync(options);
    }

    // Again until nothing moves and nothing has come, as in a list that loads on sight
    private async Task ScrollAsync(int index, ScrollAction scroll, CancellationToken cancellationToken)
    {
        if (scroll.Selector is { } selector) await WaitUntilThereAsync(selector);

        var start = clock.Now;
        string? place = null;

        for (var scrolls = 0; scrolls < scroll.MaxScrolls; scrolls++)
        {
            // Another one may take as long as all before it, and the action must not fail for it
            if (clock.Since(start) > limits.LongestAction / 2)
            {
                _warnings.Add($"{NameOf(index, scroll)} ended after {scrolls} scrolls, for lack of time.");
                return;
            }

            var before = place;
            place = await ScrollOnceAsync(scroll);
            if (place == before) return;

            await SettleAsync(cancellationToken);
        }
    }

    // Where the page or the box stands afterwards, and how large it is
    private async Task<string> ScrollOnceAsync(ScrollAction scroll)
    {
        var amount = scroll.Amount ?? new ScrollAmount(ScrollUnit.Viewport);
        var place = await scripts.RunAsync<string>(
            Scroll,
            scroll.Selector ?? "",
            scroll.Direction.ToString().ToLowerInvariant(),
            amount.Unit.ToString().ToLowerInvariant(),
            amount.Pixels);

        return place ?? throw new ActionFailedException("names an element Crawlstone cannot scroll");
    }

    private Task WaitUntilThereAsync(string selector)
    {
        var options = new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Attached,
            Timeout = 0
        };

        return FirstOf(selector).WaitForAsync(options);
    }

    private async Task ShootAsync(ScreenshotAction shot, CancellationToken cancellationToken)
    {
        var format = shot.Format ?? (shot.Quality is null ? ImageFormat.Png : ImageFormat.Jpeg);

        var spec = new ScreenshotSpec(shot.FullPage, shot.Quality, format, shot.Viewport)
        {
            Selector = shot.Selector,
            Clip = shot.Clip
        };
        var before = page.ViewportSize!;
        if (shot.Viewport is { } viewport) await page.SetViewportSizeAsync(viewport.Width, viewport.Height);

        var (image, warnings) = await visit.ShootAsync(spec, cancellationToken);
        if (shot.Viewport is not null) await page.SetViewportSizeAsync(before.Width, before.Height);

        if (image is null) throw new ActionFailedException("names a part the page doesn't show");

        Count(image.Content.Length);
        _screenshots.Add(image);
        _warnings.AddRange(warnings);
    }

    private async Task ScrapeAsync()
    {
        var html = await visit.ReadHtmlAsync();
        Count(html.Length);
        _scrapes.Add(new CapturedPage(visit.CurrentUrl, Encoding.UTF8.GetString(html)));
    }

    private async Task RunScriptAsync(ScriptAction script, CancellationToken cancellationToken)
    {
        way.Listen();
        var output = await _callerScript.RunAsync(script.Source, cancellationToken);
        Count(output.Value is { } value ? Encoding.UTF8.GetByteCount(value.GetRawText()) : 0);
        _outputs.Add(output);
        visit.Bounds.Finish();
        await visit.ArriveAsync(cancellationToken);
        await scripts.WaitForElementsAsync();
    }

    private async Task PrintAsync(PdfAction pdf)
    {
        var content = await _printer.PrintAsync(pdf, limits.Bytes - _bytes) ?? throw TooLarge();
        Count(content.Length);
        _pdfs.Add(content);
    }

    private async Task SettleAsync(CancellationToken cancellationToken)
    {
        await visit.SettleAsync(cancellationToken);
        await scripts.WaitForElementsAsync();
    }

    private ILocator FirstOf(string selector) => page.Locator($"css={selector}").First;

    private void Count(int bytes)
    {
        _bytes += bytes;
        if (_bytes > limits.Bytes) throw TooLarge();
    }

    private CrawlstoneException TooLarge() => BodyReader.TooLarge(new BodyLimit(limits.Bytes));

    private string TimedOut(PageAction action)
    {
        var seconds = $"{limits.LongestAction.TotalSeconds:0.#} seconds";
        if (way.Departure is not null)
            return $"did not finish within {seconds}: the page was on its way to another address, which did not answer";

        return SelectorOf(action) is null
            ? $"did not finish within {seconds}"
            : $"did not finish within {seconds}: its element may be missing or unusable";
    }

    private static CrawlstoneException Translate(int index, PageAction action, PlaywrightException exception)
    {
        if (exception.Message.Contains("Unknown key"))
            return Failure(index, action, "names a key the browser does not know");

        if (BadSelector.Any(exception.Message.Contains))
        {
            var message = $"{NameOf(index, action)} has a selector that is not valid CSS.";

            return new CrawlstoneException(new CrawlstoneError(ErrorCode.InvalidRequest, message), exception);
        }

        return Failure(index, action, "could not be performed on this page", exception);
    }

    private static CrawlstoneException Failure(int index, PageAction action, string what, Exception? cause = null) =>
        new(new CrawlstoneError(ErrorCode.Unprocessable, $"{NameOf(index, action)} {what}."), cause);

    // By position and selector, never by what was typed or run, which can be a password
    private static string NameOf(int index, PageAction action)
    {
        var type = action.GetType().Name.Replace("Action", "").ToLowerInvariant();
        var selector = SelectorOf(action);

        return selector is null
            ? $"actions[{index}] ({type})"
            : $"actions[{index}] ({type} `{selector[..Math.Min(selector.Length, MostQuoted)]}`)";
    }

    // The element an action waits for, or null
    public static string? SelectorOf(PageAction action) =>
        action switch
        {
            WaitAction wait => wait.Selector,

            ClickAction click => click.Selector,

            TypeAction type => type.Selector,

            ScrollAction scroll => scroll.Selector,

            _ => null
        };
}
