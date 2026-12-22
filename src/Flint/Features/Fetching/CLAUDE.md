# Traps: fetching: Chrome, actions, HTTP

What concerns an `http` proxy, `Fetching/Http` and `Fetching/Robots` too, stands in `../Proxies/CLAUDE.md`.

- The fetcher's timeouts and gaps run on `NetworkClock`, which is real time in host tests too. Only what is stored, such
  as when a robots.txt expires, follows the fixture's `Clock`.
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
  Flint runs in that world later must be made in `Prepare`, before a script could change the language there.
- What actions type is for the site the caller named (`NamedSite`). Whatever reaches the page calls `ActionBounds.Check`
  right before, behind every wait: the page may have left by itself meanwhile, and the next one has fields too. Only an
  action that can lead elsewhere lifts it.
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
- `SocketsHttpHandler` takes an `SslStream` from its `ConnectCallback` for the site's own TLS and sends the request for an
  https page into it as it is. A tunnel through a proxy that is reached over TLS is handed over as a `TunnelStream`.
