using System.Text;
using Flint.Features.Fetching.Http;
using Flint.Infrastructure.Errors;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>Performs a request's actions in order, each within its own limit.</summary>
internal sealed class ActionRunner(
    PageVisit visit, IPage page, PageScripts scripts, ICDPSession session, NetworkClock clock, PageLimits limits,
    ActionProgress progress)
{
    private const int MostClicks = 100;

    private const int MostQuoted = 100;

    private const string Scroll =
        """
        (selector, direction, unit, pixels) => {
            const box = selector === '' ? null : document.querySelector(selector);
            const view = box ?? document.documentElement;
            const sign = direction === 'up' || direction === 'left' ? -1 : 1;
            const across = direction === 'left' || direction === 'right';
            const far = unit === 'max' ? 1e9
                : unit === 'viewport' ? (across ? view.clientWidth : view.clientHeight)
                : pixels;
            (box ?? window).scrollBy({
                left: across ? sign * far : 0, top: across ? 0 : sign * far, behavior: 'instant'
            });
            return true;
        }
        """;

    private readonly List<CapturedImage> _screenshots = [];

    private readonly List<CapturedPage> _scrapes = [];

    private readonly List<ScriptOutput> _outputs = [];

    private readonly List<byte[]> _pdfs = [];

    private readonly List<string> _warnings = [];

    private readonly CallerScript _callerScript = new(page, session, clock);

    // All results together, so that fifty screenshots are not fifty times the limit of one
    private long _bytes;

    public async Task<PerformedActions> RunAsync(
        IReadOnlyList<PageAction> actions, CancellationToken cancellationToken)
    {
        var hadDownload = visit.HasStartedDownload;

        for (var index = 0; index < actions.Count; index++)
        {
            progress.Begin(NameOf(index, actions[index]), index, actions.Count);
            await RunWithinLimitAsync(index, actions[index], cancellationToken);

            // A refused address leaves the browser on its error page
            visit.EnsureArrived();
            if (!hadDownload && visit.HasStartedDownload)
                throw Failure(index, actions[index], "started a download, which Flint refuses");

            progress.Finish(index + 1, actions.Count);
        }

        var results = new ActionResults
        {
            Screenshots = _screenshots,
            Scrapes = _scrapes,
            Scripts = _outputs,
            Pdfs = _pdfs
        };

        return new PerformedActions(results, _warnings);
    }

    private async Task RunWithinLimitAsync(int index, PageAction action, CancellationToken cancellationToken)
    {
        var time = action is WaitAction { Milliseconds: { } asked }
            ? limits.LongestAction + TimeSpan.FromMilliseconds(asked)
            : limits.LongestAction;

        using var limit = new Deadline(time, clock, cancellationToken);
        var performing = PerformAsync(action, limit.Token);

        try
        {
            await performing.WaitAsync(limit.Token);
        }
        catch (OperationCanceledException) when (limit.HasPassed)
        {
            throw Failure(index, action, TimedOut(action));
        }
        catch (ScriptFailedException exception)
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

    private Task PerformAsync(PageAction action, CancellationToken cancellationToken) =>
        action switch
        {
            WaitAction wait => WaitAsync(wait, cancellationToken),

            ClickAction click => ClickAsync(click, cancellationToken),

            TypeAction type => TypeAsync(type, cancellationToken),

            PressAction press => PressAsync(press, cancellationToken),

            ScrollAction scroll => ScrollAsync(scroll, cancellationToken),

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

    private async Task ClickAsync(ClickAction click, CancellationToken cancellationToken)
    {
        var options = new LocatorClickOptions
        {
            Timeout = 0
        };

        await FirstOf(click.Selector).ClickAsync(options);
        await SettleAsync(cancellationToken);
        if (!click.All) return;

        var all = page.Locator($"css={click.Selector}");

        // Counted each time, since a click may add or remove some
        for (var next = 1; next < MostClicks && next < await all.CountAsync(); next++)
        {
            await all.Nth(next).ClickAsync(options);
            await SettleAsync(cancellationToken);
        }
    }

    private async Task TypeAsync(TypeAction type, CancellationToken cancellationToken)
    {
        if (type.Selector is { } selector)
        {
            var options = new LocatorFocusOptions
            {
                Timeout = 0
            };

            await FirstOf(selector).FocusAsync(options);
        }

        await page.Keyboard.TypeAsync(type.Text);
        await SettleAsync(cancellationToken);
    }

    private async Task PressAsync(PressAction press, CancellationToken cancellationToken)
    {
        await page.Keyboard.PressAsync(press.Key);
        await SettleAsync(cancellationToken);
    }

    private async Task ScrollAsync(ScrollAction scroll, CancellationToken cancellationToken)
    {
        if (scroll.Selector is { } selector)
        {
            var options = new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Attached,
                Timeout = 0
            };

            await FirstOf(selector).WaitForAsync(options);
        }

        var amount = scroll.Amount ?? new ScrollAmount(ScrollUnit.Viewport);
        await scripts.RunAsync<bool>(
            Scroll,
            scroll.Selector ?? "",
            scroll.Direction.ToString().ToLowerInvariant(),
            amount.Unit.ToString().ToLowerInvariant(),
            amount.Pixels);

        await SettleAsync(cancellationToken);
    }

    private async Task ShootAsync(ScreenshotAction shot, CancellationToken cancellationToken)
    {
        var format = shot.Quality is null
            ? ImageFormat.Png
            : ImageFormat.Jpeg;

        var spec = new ScreenshotSpec(shot.FullPage, shot.Quality, format, shot.Viewport);
        var before = page.ViewportSize!;
        if (shot.Viewport is { } viewport) await page.SetViewportSizeAsync(viewport.Width, viewport.Height);

        var (image, warnings) = await visit.ShootAsync(spec, cancellationToken);
        if (shot.Viewport is not null) await page.SetViewportSizeAsync(before.Width, before.Height);

        Count(image!.Content.Length);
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
        var output = await _callerScript.RunAsync(script.Source, cancellationToken);
        Count(output.Value is { } value ? Encoding.UTF8.GetByteCount(value.GetRawText()) : 0);
        _outputs.Add(output);
        await SettleAsync(cancellationToken);
    }

    private async Task PrintAsync(PdfAction pdf)
    {
        var options = new PagePdfOptions
        {
            Format = pdf.Format,
            Landscape = pdf.Landscape,
            Scale = (float)pdf.Scale,
            PrintBackground = true
        };

        var content = await page.PdfAsync(options);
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
        if (_bytes > limits.Bytes) throw BodyReader.TooLarge(new BodyLimit(limits.Bytes));
    }

    private string TimedOut(PageAction action)
    {
        var seconds = $"{limits.LongestAction.TotalSeconds:0.#} seconds";

        return SelectorOf(action) is null
            ? $"did not finish within {seconds}"
            : $"did not finish within {seconds}: its element may be missing or unusable";
    }

    private static FlintException Translate(int index, PageAction action, PlaywrightException exception)
    {
        if (exception.Message.Contains("Unknown key"))
            return Failure(index, action, "names a key the browser does not know");

        if (exception.Message.Contains("parsing selector") || exception.Message.Contains("not a valid selector"))
        {
            var message = $"{NameOf(index, action)} has a selector that is not valid CSS.";

            return new FlintException(new FlintError(ErrorCode.InvalidRequest, message), exception);
        }

        return Failure(index, action, "could not be performed on this page", exception);
    }

    private static FlintException Failure(int index, PageAction action, string what, Exception? cause = null) =>
        new(new FlintError(ErrorCode.Unprocessable, $"{NameOf(index, action)} {what}."), cause);

    // By position and selector, never by what was typed or run, which can be a password
    private static string NameOf(int index, PageAction action)
    {
        var type = action.GetType().Name.Replace("Action", "").ToLowerInvariant();
        var selector = SelectorOf(action);

        return selector is null
            ? $"actions[{index}] ({type})"
            : $"actions[{index}] ({type} `{selector[..Math.Min(selector.Length, MostQuoted)]}`)";
    }

    private static string? SelectorOf(PageAction action) =>
        action switch
        {
            WaitAction wait => wait.Selector,

            ClickAction click => click.Selector,

            TypeAction type => type.Selector,

            ScrollAction scroll => scroll.Selector,

            _ => null
        };
}
