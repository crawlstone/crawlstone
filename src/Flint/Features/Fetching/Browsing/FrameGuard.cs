using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Keeps what is typed out of the frames of other sites. Any of them can take the focus at any moment, so the frame
/// itself lets no key in: its first listener takes each away before a script or a field there gets it. Playwright adds
/// it to every frame before the frame's own scripts, and whoever writes a document anew takes it off for a moment.
/// </summary>
internal static class FrameGuard
{
    // It takes every key, since all of them come from Flint
    private const string TakeKeys =
        """
        const isForeign = () => {
            try {
                if (window === top || self.origin === top.origin) return false;
            } catch {
                // Another site
            }

            const { ancestorOrigins } = location;
            const site = ancestorOrigins[ancestorOrigins.length - 1] ?? 'null';
            if (site === 'null' || self.origin === 'null') return true;
            const [named, own] = [new URL(site), location].map(url => ({
                scheme: url.protocol, port: url.port, host: url.hostname.replace(/^www\.(?=.)/, '')
            }));
            const isUpgrade = named.scheme === 'http:' && own.scheme === 'https:' && !named.port && !own.port;
            return named.host !== own.host || !isUpgrade && (named.scheme !== own.scheme || named.port !== own.port);
        };

        if (isForeign()) {
            const { apply } = Reflect;
            const { preventDefault, stopImmediatePropagation } = Event.prototype;
            const { addEventListener } = EventTarget.prototype;
            const types = ['keydown', 'keypress', 'keyup', 'beforeinput', 'input', 'compositionstart',
                'compositionupdate', 'compositionend', 'textInput'];
            const take = event => {
                if (!event.isTrusted) return;
                apply(preventDefault, event, []);
                apply(stopImmediatePropagation, event, []);
            };
            const guard = () => {
                for (const type of types) apply(addEventListener, window, [type, take, true]);
            };

            guard();
            new MutationObserver(guard).observe(document, { childList: true });
        }
        """;

    // Down to the last frame this one can look into; null when the focus is in none of another origin
    private const string FocusedFrame =
        """
        () => {
            let element = document.activeElement;
            while (element) {
                const inner = element.shadowRoot?.activeElement ?? element.contentDocument?.activeElement;
                if (!inner) break;
                element = inner;
            }

            return element && 'contentDocument' in element && !element.contentDocument ? element : null;
        }
        """;

    public static Task AttachAsync(IPage page) => page.AddInitScriptAsync(TakeKeys);

    /// <summary>Whether what is typed now would go into a frame of another site than the page's.</summary>
    public static async Task<bool> HasFocusAsync(IPage page)
    {
        var site = new NamedSite(new Uri(page.Url));
        var frame = page.MainFrame;

        while (true)
        {
            var focused = await frame.EvaluateHandleAsync(FocusedFrame);
            if (focused.AsElement() is not { } element) return false;
            if (await element.ContentFrameAsync() is not { } inner) return true;
            if (!site.Covers(await inner.EvaluateAsync<string>("() => self.origin"))) return true;

            frame = inner;
        }
    }
}
