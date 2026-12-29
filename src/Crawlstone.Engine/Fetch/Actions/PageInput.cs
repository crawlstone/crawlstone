using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Bounds;
using Crawlstone.Engine.Fetch.Visits;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Fetch.Actions;

// Clicks and types for the caller; the page can't leave for another site between a check and the key it allowed
internal sealed class PageInput(
    PageVisit visit, PageWay way, LedNavigations navigations, IPage page, PageScripts scripts,
    NetworkClock clock)
{
    private const int MostClicks = 100;

    // Milliseconds in which a script may still add the elements that are to be clicked, if there will be any
    private const float LongestWaitForAny = 2_000;

    private const string Enter = "Enter";

    // How Playwright says that the element went away before it clicked; behind the click it asks the page nothing
    private static readonly string[] Gone = ["not attached", "context was destroyed", "Cannot find context"];

    // Their effect can be the way to another page, as a form's or a link's. Any other key only edits or moves about
    private static readonly HashSet<string> LeadingKeys = [Enter, "NumpadEnter", "Space", " "];

    // Playwright would wait for the page a click begins to load, which the hold may keep back
#pragma warning disable CS0612
    private static readonly ElementHandleClickOptions ClickOnly = new()
    {
        Timeout = 0,
        NoWaitAfter = true
    };
#pragma warning restore CS0612

    private static readonly LocatorClickOptions OnlyWait = new()
    {
        Timeout = 0,
        Trial = true
    };

    private static readonly LocatorElementHandleOptions AnyTime = new()
    {
        Timeout = 0
    };

    public async Task ClickAsync(ClickAction click, CancellationToken cancellationToken)
    {
        if (click.All)
            await ClickAllAsync(click.Selector, cancellationToken);
        else
            await ClickAsync(FirstOf(click.Selector), cancellationToken);

        await RestAsync(cancellationToken);
    }

    public async Task TypeAsync(TypeAction type, CancellationToken cancellationToken)
    {
        if (type.Selector is { } selector)
        {
            var options = new LocatorFocusOptions
            {
                Timeout = 0
            };

            await FirstOf(selector).FocusAsync(options);
        }

        await EnterAsync(type.Text, cancellationToken);
        await RestAsync(cancellationToken);
    }

    public async Task PressAsync(PressAction press, CancellationToken cancellationToken)
    {
        if (IsLeading(press.Key))
            await LeadAsync(press.Key, cancellationToken);
        else
            await MoveAsync(press.Key, cancellationToken);

        await RestAsync(cancellationToken);
    }

    private async Task MoveAsync(string key, CancellationToken cancellationToken)
    {
        await using var frames = new FramePause(page, clock);
        using var hold = way.Hold();

        // Tab is the way into such a frame and out of it, and no text
        if (key is "Tab" or "Shift+Tab")
        {
            visit.Bounds.Check(cancellationToken);
        }
        else
        {
            await StopAsync(hold, frames);
            await CheckFocusAsync(hold, cancellationToken);
        }

        await page.Keyboard.PressAsync(key);
    }

    // With whatever is held down beside it
    private static bool IsLeading(string key) => LeadingKeys.Contains(key == " " ? key : key.Split('+')[^1]);

    // The page rests only behind the last one or a new page, or a hundred clicks would never fit into the limit
    private async Task ClickAllAsync(string selector, CancellationToken cancellationToken)
    {
        var all = page.Locator($"css={selector}");
        if (!await AppearsAsync(selector)) return;

        var moves = way.Moves;
        var next = 0;

        for (var clicks = 0; clicks < MostClicks; clicks++)
        {
            var count = await CountAsync(all, next, cancellationToken);
            if (next >= count) return;

            var arrivals = way.Arrivals;
            await ClickAsync(all.Nth(next), cancellationToken);
            if (way.IsLeaving || way.Arrivals != arrivals) await ArriveAsync(cancellationToken);

            // The others were on the site it has left
            if (way.Moves != moves) return;

            // A click may take its own element away, which moves the others up
            var gone = Math.Max(0, count - await all.CountAsync());
            next = Math.Max(0, next + 1 - gone);
        }
    }

    // For one element of the page that is checked, since the selector may find one on the next site too
    private async Task ClickAsync(ILocator target, CancellationToken cancellationToken)
    {
        while (!await TryClickAsync(target, cancellationToken))
        {
            // The page has put another element in its place
        }
    }

    private async Task<bool> TryClickAsync(ILocator target, CancellationToken cancellationToken)
    {
        await target.ClickAsync(OnlyWait);
        var element = await target.ElementHandleAsync(AnyTime);
        var isGone = false;
        await navigations.PerformAsync(CheckAsync, ClickOnceAsync);

        return !isGone;

        async Task ClickOnceAsync()
        {
            try
            {
                await element.ClickAsync(ClickOnly);
            }
            catch (PlaywrightException exception) when (IsGone(exception))
            {
                isGone = true;
            }
        }

        Task CheckAsync(PageHold hold)
        {
            visit.Bounds.Check(cancellationToken);
            return Task.CompletedTask;
        }
    }

    private static bool IsGone(PlaywrightException exception) => Gone.Any(exception.Message.Contains);

    // What the last click brings may take a moment
    private async Task<int> CountAsync(ILocator all, int next, CancellationToken cancellationToken)
    {
        var count = await all.CountAsync();
        if (next < count) return count;

        await ArriveAsync(cancellationToken);

        return await all.CountAsync();
    }

    // A line break is typed as Enter, which sends a form. What follows it is for the same site as what came before
    private async Task EnterAsync(string text, CancellationToken cancellationToken)
    {
        var moves = way.Moves;
        var rest = text;

        while (rest.Length > 0)
        {
            var end = rest.AsSpan().IndexOfAny('\r', '\n');
            var line = end < 0 ? rest : rest[..end];
            if (line.Length > 0) await TypeAsync(line, cancellationToken);
            if (end < 0) return;

            var arrivals = way.Arrivals;
            await LeadAsync(Enter, cancellationToken);
            rest = rest[(end + LengthOfBreak(rest.AsSpan(end)))..];
            if (rest.Length == 0) return;

            // The next page may be there already, but not ready
            if (way.IsLed || way.IsLeaving || way.Arrivals != arrivals) await ArriveAsync(cancellationToken);
            if (way.Moves != moves) throw new PageStrayedException(PageStrayedException.LineLedAway);
        }
    }

    // Windows writes one line break as two characters, and a second Enter would send a form twice
    private static int LengthOfBreak(ReadOnlySpan<char> text) => text.StartsWith("\r\n") ? 2 : 1;

    private Task LeadAsync(string key, CancellationToken cancellationToken) =>
        navigations.PerformAsync(
            hold => CheckFocusAsync(hold, cancellationToken), () => page.Keyboard.PressAsync(key));

    // Or another page that comes meanwhile gets the rest of the text, or a frame that takes the focus
    private async Task TypeAsync(string line, CancellationToken cancellationToken)
    {
        way.Forget();

        // For a line alone: the page behind a line break may wait for its frames before it is ready
        await using var frames = new FramePause(page, clock);
        using var hold = way.Hold();
        await StopAsync(hold, frames);
        await CheckFocusAsync(hold, cancellationToken);
        await page.Keyboard.TypeAsync(line);

        // The page itself may have given it to one
        var isAtHome = FrameFocus.IsAtHomeAsync(page);
        if (await hold.FinishesAsync(isAtHome) && !await isAtHome)
            throw new PageStrayedException(PageStrayedException.FocusInFrame);
    }

    private static async Task StopAsync(PageHold hold, FramePause frames)
    {
        var stopping = frames.StopAsync();
        if (!await hold.FinishesAsync(stopping)) throw new PageStrayedException();
        if (!await stopping) throw new PageStrayedException(PageStrayedException.FrameReadsAlong);
    }

    // Whether the focus is where the key belongs, asked while the page is held
    private async Task CheckFocusAsync(PageHold hold, CancellationToken cancellationToken)
    {
        if (visit.Bounds.HasStrayed) throw new PageStrayedException();

        var isAtHome = FrameFocus.IsAtHomeAsync(page);
        if (!await hold.FinishesAsync(isAtHome)) throw new PageStrayedException();
        if (!await isAtHome) throw new PageStrayedException(PageStrayedException.FocusInFrame);

        visit.Bounds.Check(cancellationToken);
    }

    private async Task<bool> AppearsAsync(string selector)
    {
        var options = new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Attached,
            Timeout = LongestWaitForAny
        };

        try
        {
            await FirstOf(selector).WaitForAsync(options);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    private async Task RestAsync(CancellationToken cancellationToken)
    {
        visit.Bounds.Finish();
        await ArriveAsync(cancellationToken);
    }

    private async Task ArriveAsync(CancellationToken cancellationToken)
    {
        await visit.ArriveAsync(cancellationToken);
        await scripts.WaitForElementsAsync();
    }

    private ILocator FirstOf(string selector) => page.Locator($"css={selector}").First;
}
