# Traps: fetching, Chrome, actions

Proxies, `Fetch/Http` and `Fetch/Robots` have their traps in `../Proxies/CLAUDE.md`.

## Network and isolation

- Chrome's only way out is `EgressGateway`. A new launch flag, context option or CDP call must not open another;
  `BrowserIsolationTests` tries WebRTC, QUIC and preconnect.
- `--enable-features` in `ChromeLaunch` replaces Playwright's own list. Keep Playwright's features in it, also after an
  update.
- Send a caller's headers through `RequestHook` only. Playwright's `ExtraHTTPHeaders` follow a redirect to another
  site.
- No key may copy or paste: `ClipboardKeys` refuses those.
- Prefetching and prerendering stay off: such a page is shown without a request `RequestHook` sees.
- `SocketsHttpHandler` uses an `SslStream` from its `ConnectCallback` as the site's own TLS, so an https page would go
  out readable. Hand over a tunnel through a TLS proxy as a `TunnelStream`.
- `SocketsHttpHandler` repeats a GET when the first connection closes without an answer.

## Actions

- Actions run once. Whatever could start a fetch over asks `ActionProgress.HasBegun`, and a later failure leaves
  through `EndWith`, whose status no client repeats.
- Chrome resends a request, forms too, when a reused connection breaks. The gateway answers a broken form itself over
  http, and `RequestHook` ends the host's tunnels before a form goes out over https.
- Run a caller's script through `CallerScript`, never `PageScripts`, which runs it again after a navigation. Create
  what Crawlstone needs there in `Prepare`, before a script can change the language.
- Actions type only on the site the caller named (`NamedSite`), or one their own action led to (`PageWay`). Take a
  `PageWay.Hold`, then ask `ActionBounds.Check`, before anything reaches the page. Never lift the bounds.
- Type through `PageInput`, never `Keyboard`: a frame of another site can take the focus at any moment. `FramePause`
  stops those frames' scripts meanwhile, which needs one process per origin (`ChromeLaunch`).
- Tell a script's error by its kind and line. Its words can hold a password.

## Waiting for a page

- Playwright's load states and `DOMContentLoaded` may never come: the script leaves for a file, the answer breaks off,
  the page calls `stop()`. Wait with `PageScripts`, bound by the fetch's token.
- While a navigation is under way, Chrome answers no call to the page. Inside a hold, wait through
  `PageHold.FinishesAsync`. `PageRecall` alone ends a navigation that hangs, never one an action may have started.
- `PagePatience` splits the time: half for the page itself, four fifths when the caller waits for an element or an
  action. Whoever starts a wait updates what is still to come (`Pending`, `PendingActions`), or the request times out
  with its page in hand.
- `request.Timeout` in a rung is that attempt's time, not the caller's.
- When Chrome dies, a navigating page raises nothing. A loop that asks only `PageWay` must also ask
  `PageActivity.IsClosed`.
- Read a text and its response together (`ReadTogetherAsync`): the next page's response can arrive before the page.
- Refreshes under 1 s are followed five times (`RefreshesAtOnce`). A page that asks for more is unfinished: it carries
  a warning and is never cached.
- Asking `PageWork` twice shortens the window it measures.
- Before a picture call `PageFonts`, which bounds the wait. Playwright alone waits for fonts forever.
- A context's number names no page, since another site counts from 1 again. Pass an object made in the page instead.

## Judging a page

- With under 200 characters of its own text, a page isn't finished just because the network is quiet; `PageReadiness`
  decides. A test page of one sentence with a script takes all of `MaxSettleMs`: give it a heading, link or button.
- `HalfWritten` sends a page to Chrome when its data is ten times its text, or a component stands empty five times.
  Finished pages bring data too, so don't lower this.
- A refusal that answers 200 is known by `OkFragments`, on pages with little text only. Try a new mark on many real
  pages first: good pages carry vendors' scripts too.
- An image from a `data:` address is no content.
- A warning about the page itself belongs in `ContentWarnings`, or the cached copy loses it.

## Chrome itself

- What a page can repeat without end goes through `PageFlood`. Playwright's process is shared and unbounded, and every
  listener on a context makes it keep messages.
- A new Chrome changes `deploy/Dockerfile`, `ChromeIdentity.MajorVersion` and `ChromeIdentity.Brands`.
- Chrome has its sandbox in the container only with `deploy/chrome/seccomp.json`, and never as root. `ChromeStarter`
  decides; test it with `ScriptedChrome`.
- Timeouts here run on `NetworkClock`, real time even in host tests; only stored times follow the fixture's `Clock`. In
  the contract collection `ContractFixture.FetchTime` stands still until the test advances it.
