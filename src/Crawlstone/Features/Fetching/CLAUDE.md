# Traps: fetching: Chrome, actions, HTTP

What concerns an `http` proxy, `Fetching/Http` and `Fetching/Robots` too, stands in `../Proxies/CLAUDE.md`.

- The fetcher's timeouts and gaps run on `NetworkClock`, which is real time in host tests too. Only what is stored, such
  as when a robots.txt expires, follows the fixture's `Clock`. In the contract collection it is `ContractFixture.FetchTime`,
  which stands still: no gap, limit or `waitForMs` of the fetcher ends there unless the test advances it.
- Chrome's only way out is `EgressGateway`, which checks every address. A new launch flag, context option or CDP call
  must not open another: `BrowserIsolationTests` tries WebRTC, QUIC, preconnect and the like. In Chrome 158 the WebRTC
  switch is `--webrtc-ip-handling-policy`; the one with `force-` in front does nothing.
- A caller's headers reach a browser page through `RequestHook` only. Playwright's `ExtraHTTPHeaders` and route
  overrides follow a redirect to another site.
- Playwright's load states never come for a page whose script leaves for a file or a 204 while it loads. Wait with
  `PageScripts`, and bound every wait by the fetch's token.
- A request's actions run once, since a form may have been sent. `ActionProgress` alone decides: whatever could start a
  fetch over asks its `HasBegun`, and a failure after that leaves through `EndWith`, whose status no client repeats.
- Chrome sends a request again by itself, a form too, when a connection it used before breaks off without an answer. So
  the gateway answers a broken form over http, and `RequestHook` ends the host's tunnels before a form goes out over
  https, in a scrape with actions alone: a page's other streams end with them.
- A caller's script runs through `CallerScript`, never `PageScripts`, which runs a script again after a navigation. What
  Crawlstone runs in that world later must be made in `Prepare`, before a script could change the language there.
- What actions type is for the site the caller named (`NamedSite`), and for one an action of theirs led to directly
  (`PageWay`): `LedNavigations` and `CallerScript` tell which navigation an input or a script began itself. Whatever
  reaches the page takes a `PageWay.Hold` and then asks `ActionBounds.Check`; never lift the bounds for what comes
  later.
- While a navigation is on its way, held back ones too, Chrome answers no script call to the page. Within a hold wait
  through `PageHold.FinishesAsync`, or the hold waits for itself.
- A key goes to whatever has the focus, and a frame of another site can take it at any moment: hidden, `inert`, or
  through a child that runs no script. `FramePause` stops the scripts of those frames while text is typed; `FrameGuard`
  inside them alone fails. Text goes through `PageInput`, never through `Keyboard` directly.
- `Debugger.pause` holds a frame at its next statement only, and a timer bound to a native function has none:
  `FramePause` gives it one and waits. It stops a process, so `ChromeLaunch` gives each origin its own. While the page
  is held, `RequestHook` keeps back a frame's request and its answer.
- A page Chrome fetched or rendered ahead is shown without a request `RequestHook` sees, so both are off:
  `ChromeLaunch`. Its `--enable-features` replaces Playwright's own, whose features stand there too and follow its
  updates.
- A context's number names no page: another site counts from 1 again. A call that must reach the page it was meant for
  passes an object made there, which Chrome refuses anywhere else.
- A script that waits for a timer or a socket asks the network nothing, so quiet alone doesn't end the wait for a page
  whose own part has under 200 characters: `PageReadiness` says whether it is written. Its own part is its `main` and the
  running text beside menus, header, footer, dialogs and what is pinned; links beside `main` are a menu. A test page of one
  sentence with a script takes all of `MaxSettleMs`: give it a heading, a link or a button, and beside a menu inside `main`.
- A picture from a `data:` address is no content: sites lay an empty one over the page or in the place of a later one.
- A server can leave parts to the script: `HalfWritten` sends a page to Chrome whose data (`DataText`) is ten times what it
  shows, or in which one component stands empty five times. A finished page brings its data too, so nothing less is a sign.
- `PageWork` measures how much a page worked since it was asked last: whoever asks twice shortens the window.
- Chrome has its sandbox in the container only with `deploy/chrome/seccomp.json`; as root, as in the VM's tests, never.
  `ChromeStarter` alone decides, and tests of it take `ScriptedChrome`.
- A new Chrome changes the `Dockerfile`, `ChromeIdentity.MajorVersion` and `ChromeIdentity.Brands`, whose words Chrome
  shuffles with each version.
- `SocketsHttpHandler` sends a GET again over a new connection when the first one closes without an answer.
- A wall that answers 200 is known by `OkFragments` alone, on a page with little text. A mark that good pages carry too, such
  as a vendor's script, needs a second one: try it on many real pages first. The browser shows the text of a refusal's
  frame, plain HTTP doesn't.
- Playwright waits for a page's fonts without an end before a picture. `ChromeProcess` switches that off with a variable of
  Playwright's own, and `PageFonts` waits with a limit: whatever shows a page to somebody calls it first.
- A warning about the page itself, not its picture, stands in `ContentWarnings`, or the cached copy loses it.
- `SocketsHttpHandler` takes an `SslStream` from its `ConnectCallback` for the site's own TLS and sends the request for
  an https page into it as it is. A tunnel through a proxy that is reached over TLS is handed over as a `TunnelStream`.
- Playwright's process is shared by all pages of a Chrome and has no bound of its own. A listener on a context makes it send
  and keep every message: what a page can repeat without an end belongs into `PageFlood`.
- While a page is on its way to the next one, Chrome answers no call to it: no script, picture, PDF or click.
  `PageRecall` alone ends that, beside whatever waits: once the page has been away as long as there is time left
  (`PagePatience`), and never where an action of the caller may have led (`ActionBounds.MayHaveLed`). The page's own
  scripts run on meanwhile.
- `PagePatience` runs from before the wait for a place. Half of the time is for what a page does by itself, four fifths
  where the caller waits for an element or an action has its own limit. `Pending` says what the caller has yet to wait
  for, and `PendingActions` what the actions have: on another site their times don't count, their element does until it
  is clear that none will run. Whoever begins a part of it sets the rest: a time among it (`waitForMs`, `wait`) comes
  off what a page has, or the request ends in a timeout with its page in hand. What an action took early for want of its
  limit is waited for again behind the last one, not by the next: that one would have no time left to do anything.
- With its Chrome gone, a page that is on its way stays so for good and raises nothing. A loop that asks only `PageWay` ends
  with `PageActivity.IsClosed`.
- Arrivals, not requests, tell which page is there: the answer of the next one may come before it does, so read a text and its
  answer together (`ReadTogetherAsync`), and after a stop take `PageActivity.Shown`.
- `DOMContentLoaded` never comes when the answer breaks off, the page calls `stop()`, or `document.open` begins it anew.
  Wait for elements with `PageScripts`, which knows them; an answer that breaks off ends the visit (`BreakOff`).
- Chrome follows a refresh of 0 s before anybody looks; `PageWay.FirstRefresh` tells. It counts the seconds of a later
  one only once the whole page has loaded, so a script that never comes keeps the page waiting for good.
- Refreshes at once, under 1 s and by element or header, are counted since the last page an action led to, whatever their
  addresses: a page waits for its site that way, and two can lead to each other for ever. Chrome follows five
  (`RefreshesAtOnce`). A page that asks for one more stays (`PageWay.IsEndless`), and one that is read before it got to its
  own is `PageRefresh.IsPending`: both are unfinished, with a warning and never cached. With a second or more a page goes on
  as long as somebody waits. Over plain HTTP one refresh is followed; a page that still has one at once goes to the browser.
- A rung's `request.Timeout` is the time of that attempt, not the caller's.
- An error of a caller's script is told by its kind and line. Its words stand in the request log and can hold a
  password.
