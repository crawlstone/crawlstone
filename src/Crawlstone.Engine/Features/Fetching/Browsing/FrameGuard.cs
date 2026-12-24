using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// Keeps every key out of the frames of other sites, also where `FramePause` doesn't reach. Any of them can take the
/// focus at any moment, so the frame itself lets no key in: its first listener takes each away before a script or a
/// field there gets it. Playwright adds it to every frame before the frame's own scripts. Writing a document anew
/// takes all listeners off, so what does that puts this one back. Only Tab passes: it is no text, and the way out of
/// the frame.
/// </summary>
internal static class FrameGuard
{
    // It may take every key, since all of them come from Crawlstone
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

    public static Task AttachAsync(IPage page) => page.AddInitScriptAsync(TakeKeys);
}
