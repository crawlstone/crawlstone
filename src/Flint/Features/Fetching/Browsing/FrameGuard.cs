using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Keeps what is typed out of the frames of other sites. Any of them can take the focus at any moment, so the frame
/// itself lets no key in: its first listener takes each away before a script or a field there gets it. Playwright adds
/// it to every frame before the frame's own scripts. Writing a document anew takes all listeners off, so what does that
/// puts this one back. Only Tab passes: it is no text, and the way out of the frame.
/// </summary>
internal static class FrameGuard
{
    // It may take every key, since all of them come from Flint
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
            const keyOf = Object.getOwnPropertyDescriptor(KeyboardEvent.prototype, 'key').get;
            const viewOf = Object.getOwnPropertyDescriptor(Document.prototype, 'defaultView').get;
            const types = ['keydown', 'keypress', 'keyup', 'beforeinput', 'input', 'compositionstart',
                'compositionupdate', 'compositionend', 'textInput'];
            const take = event => {
                if (!event.isTrusted) return;
                if (event instanceof KeyboardEvent && apply(keyOf, event, []) === 'Tab') return;
                apply(preventDefault, event, []);
                apply(stopImmediatePropagation, event, []);
            };
            const guard = view => {
                for (let at = 0; at < types.length; at++) apply(addEventListener, view, [types[at], take, true]);
            };
            const opens = {
                __proto__: null,
                apply: (native, target, values) => {
                    const result = apply(native, target, values);
                    const view = apply(viewOf, target, []);
                    if (view) guard(view);
                    return result;
                }
            };

            guard(window);
            for (const name of ['open', 'write', 'writeln']) {
                const native = Object.getOwnPropertyDescriptor(Document.prototype, name);
                Object.defineProperty(Document.prototype, name, { ...native, value: new Proxy(native.value, opens) });
            }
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

            // The frame can lie about its origin, and its address says nothing of a sandbox
            if (!site.Covers(inner.Url)) return true;
            if (!site.Covers(await inner.EvaluateAsync<string>("() => self.origin"))) return true;

            frame = inner;
        }
    }
}
