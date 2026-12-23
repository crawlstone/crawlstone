# 20 Fetch engine

From a URL to a fetched page: rungs, ladder, egress gateway, guard, politeness, robots, browser, actions, proxies.
Library facts and measurements: `research/engine.md` §1, §2, §5, §7, §8.

## 1. Contracts (`Features/Fetching`)

```csharp
public interface IPageFetcher { Task<FetchOutcome> FetchAsync(FetchRequest request, CancellationToken cancellationToken); }

public sealed record FetchRequest(Uri Url, FetchNeeds Needs, IReadOnlyDictionary<string, string> Headers, bool SkipTls,
    ProxyUse Proxy, string? Country, IReadOnlyList<string> Languages, TimeSpan Timeout, FetchPurpose Purpose);

public sealed record FetchNeeds(BrowserMode Mode, TimeSpan Wait, string? WaitSelector, bool Mobile, bool BlockAds,
    IReadOnlyList<PageAction> Actions, ScreenshotSpec? Screenshot, TimeSpan? HostDelay)
{
    public bool RequiresBrowser { get; }     // actions, screenshot, wait, wait selector, mobile, Mode Always
}

public sealed record FetchOutcome(FetchedPage Page, FetchRung Rung, IReadOnlyList<FetchAttempt> Attempts);
public sealed record FetchedPage(Uri RequestedUrl, Uri FinalUrl, int StatusCode, string? ContentType,
    IReadOnlyDictionary<string, string> Headers, byte[] Body, Encoding? DeclaredEncoding, bool IsRendered,
    CapturedImage? Screenshot, ActionResults? Actions);
public sealed record FetchAttempt(FetchRung Rung, AttemptOutcome Outcome, string? Reason, int? StatusCode, TimeSpan Duration);

internal interface IFetchRung { FetchRung Rung { get; } Task<FetchedPage> FetchAsync(FetchRequest request, Egress egress, CancellationToken cancellationToken); }
```

`FetchRung`: `Http`, `Browser`, `ProxyHttp`, `ProxyBrowser`. `AttemptOutcome`: `Ok`, `Blocked`, `Empty`, `Failed`.
`Egress`: `Direct` or `Through(ProxyEndpoint)`. For a rendered page `Body` is the serialized DOM in UTF-8. Failures
are `CrawlstoneException`s with the network codes of `10-api-and-compat.md` §1.1.

## 2. Ladder

> **The code differs:** a blocked `ProxyHttp` goes on to `ProxyBrowser` when no browser was tried
> (`Ladder/LadderPlanner.cs`).

`LadderPlanner` is a pure function of the request, the host profile, the proxy state and the attempts so far. It
returns the next rung or "stop".

**Start:** `RequiresBrowser` → `Browser`. `Mode Never` → `Http`. A fresh `HostProfile` → its rung. Otherwise `Http`.
`Proxy Always` → the proxy variant of the start.

**Next**, after the last attempt:

| Last rung | Result | Next |
|---|---|---|
| Http | `Blocked`, `Empty`, script-only page | Browser |
| Http | not HTML and `Blocked` | ProxyHttp |
| Http | `Failed` by reset, TLS alert, timeout | Browser when the content may be HTML, once, then its proxy variant |
| Http | DNS failure, refused address, `TooLarge` | stop |
| Browser | `Blocked` or `Failed` | ProxyBrowser |
| Browser | `Empty` | stop: the page is empty |
| Browser | the navigation became a download | ProxyHttp when Http was blocked before, else Http |
| ProxyHttp | `Blocked` | stop |
| ProxyBrowser | `Blocked` or `Failed` by the proxy itself | ProxyBrowser once more with another proxy, then stop |

Constraints on every step: the rung is allowed by `Mode`, by `Proxy` and by the settings; a healthy proxy exists for
proxy rungs; the browser is enabled; at least 3 s of the timeout remain. HTTP attempts get at most 40 % of the time
left when a further rung is possible.

**Result:** the first `Ok`. Without one, the best page: a page with content beats `Empty`, `Empty` beats `Blocked`,
later beats earlier. Without any page, the last failure. A blocked result adds the warning "The site refused automated
access."

**Host profile:** `HostProfile { Host, Rung, Until }`, written when a rung above `Http` succeeded after a lower one
did not, or cleared when it did not help. Lifetime `Fetching:RememberRungHours`. One in 20 requests starts at `Http`
anyway to notice change.

## 3. Judging a page: `PageJudge`

Pure function from a `FetchedPage` to `Ok`, `Blocked(reason)`, `Empty`, `NeedsScript`.

- **Blocked:** status 202, 401, 403, 405, 429 or 503 with a challenge header or a body marker; 403 and 429 without
  any; a challenge header (`cf-mitigated`, `x-amzn-waf-action`) at any status. A CDN header or cookie alone proves
  nothing. Markers (headers, cookies, body fragments per vendor) come from `research/engine.md` §8 and live in one
  table, `BlockSignatures`, with a test per row. Body fragments count only when the visible text is under 2,000
  characters, so an article about a vendor is not judged blocked.
- **NeedsScript** (HTTP rung only): visible text under 200 characters and one of: an app root element that is empty
  (`#root`, `#app`, `#__next`, `app-root`), a `noscript` text that asks for JavaScript, more than 5 script tags with
  no paragraph.
- **Empty:** no visible text and no image.
- **Unfinished:** a page that refreshes itself at once; it goes to the browser (§7, Refresh).
- 404, 410, 5xx without markers are `Ok`: the target answered. 429 with `Retry-After` up to 10 s and time left waits and
  repeats the rung once.

## 4. Network path

### 4.1 `AddressGuard`

- `ResolveAsync(host, port)` asks `IHostResolver`, drops refused addresses and returns the rest; none left is
  `blocked_address`. A literal address skips DNS and is checked the same way. `Uri.IdnHost` is what gets checked, not
  `Host`.
- **Refused:** everything that is not global unicast, by the ranges of `research/engine.md` §2 (IPv6 by allow-list
  `2000::/3`), after unwrapping IPv4-mapped, NAT64 and 6to4 forms. Ports: 80, 443 and 1024 to 65535 except a short
  list of known service ports (3306, 5432, 6379, 9200, 11211, 27017).
- `Fetching:AllowedPrivateHosts` lists host names or `host:port` that may be private, empty by default.
- **Callers:** the `ConnectCallback` of the HTTP rung, the gateway, sitemap, robots and webhook clients. They dial the
  returned address, never the name, so a second DNS answer changes nothing.
- **Behind a proxy** (pool or system proxy) the far side resolves the name. Then the guard refuses literal private
  addresses and names that resolve privately from here, and lets a name through that does not resolve here. This limit
  is documented in the settings page's help.

### 4.2 `Egress` and `HttpEgressPool`

One `SocketsHttpHandler` per (egress with credentials, skipTls), never shared across credentials, because an open
tunnel is reused whatever the password (verified). Kept while used, disposed after 10 idle minutes:
`DecompressionMethods.All` (zstd included), `UseCookies = false`, no automatic redirects, `UseProxy = false` when
direct (the environment's proxy applies otherwise), version 2.0 with `RequestVersionOrLower` set on each request,
connect timeout from the settings, `PooledConnectionLifetime` 2 minutes. HTTP and SOCKS5 proxies through `WebProxy`
with credentials.

**System proxy.** With `Crawlstone:Egress:SystemProxy` set, "direct" means through that proxy, by CONNECT for both
schemes, and pool proxies are reached through it as well where they are public. The dev VM needs this.

### 4.3 The egress gateway

A small HTTP proxy inside Crawlstone, on a loopback port chosen by the system, used only by Chrome.

- Built on `TcpListener` as a hosted service. Handles `CONNECT host:port` (tunnel) and absolute-form plain HTTP
  (forwarded, one request per connection, hop-by-hop headers removed). WebSockets run through CONNECT.
- **Authentication:** each browser context gets a random token as its proxy password. It maps to a `GatewaySession {
  Egress, Counters, Limits, Cancellation }`. No valid token: 407. The session ends with the context, which also closes
  its tunnels.
- **It refuses its own address,** also when a private host is allowed: a page that asks for the gateway's port would
  otherwise loop (seen in the probe, 250 connections).
- It is also the only way to a SOCKS5 proxy with a password, which Chrome and Playwright refuse.
- Per connection: resolve through `AddressGuard`, dial directly, or through the egress proxy (HTTP CONNECT with basic
  authentication, SOCKS5 with user and password). Refused: 403 and a counter by reason.
- **Limits:** 64 connections per session, 200 MB per session, header size 32 KB, idle 60 s.
- Chrome starts with a dead default proxy and `--proxy-bypass-list=<-loopback>`, so nothing escapes when a context
  forgets its proxy; QUIC off; WebRTC limited to proxied routes; no DNS prefetch; no background networking. A test
  proves each: with the gateway stopped, no page loads and no socket other than loopback opens.

## 5. Politeness

- `HostGate.EnterAsync(host, delay)`: per-host semaphore of `Fetching:HostConcurrency` and a minimum gap between
  starts (`HostDelayMs`, the job's delay or robots `Crawl-delay` up to 30 s, whichever is longest). Applies to
  navigations and HTTP fetches, not to subresources. Idle hosts leave the table after 10 minutes.
- An interactive scrape and a job share the gate, first come first served. Waiting counts against the timeout.
- `429` and `503` with `Retry-After` close the gate for that host for that time, at most 60 s.

## 6. Robots

`RobotsPolicy.CheckAsync(url)` before the first rung, only for pages a caller or a crawl asks for.

- Own parser for RFC 9309: groups by product token (case-insensitive, all groups of the token merged), `*` fallback,
  longest rule wins, allow wins ties, `*` and `$`, percent-encoding normalized, 500 KiB read, unknown lines skipped,
  `Crawl-delay` and `Sitemap` read.
- Token `Fetching:RobotsAgent` ("CrawlstoneBot").
- Fetched through the HTTP rung with a 5 s limit, kept 24 h in `RobotsEntry`. 4xx except 429 means everything is
  allowed. 429, 5xx or unreachable means disallowed, as the RFC says, with the reason in the error ("robots.txt
  answered 503"); asked again after 10 minutes.
- Redirect targets on another host are checked as well.
- Off: `Fetching:RespectRobots = false` skips all of it.

## 7. Browser rung

- **`BrowserPool`:** one Chrome process, `Browser:MaxPages` leases. Starts on first use, restarts after
  `RecycleAfterPages`, after 30 minutes, on disconnect, or when a lease cannot be closed within 5 s. A recycle drains:
  new leases go to the new process, the old one is killed when its last lease ends or after 60 s. On start, processes
  left from an earlier run under Crawlstone's profile folder are killed by the recorded process id.
- **Launch:** Playwright 1.66 with `ExecutablePath = CHROME_PATH`; one `IPlaywright` per process, relaunch on
  `!IsConnected` works on it. Memory: about 330 MB idle, plan 100 to 300 MB per page.
- **Context per request:** gateway proxy with the session's token, user agent (that of the shipped Chrome without
  "Headless"), matching client hints, locale and `Accept-Language`, viewport 1366 × 768 or a phone profile, `skipTls`,
  service workers blocked, downloads refused, permissions denied, no storage kept.
- **Routing:** aborts media and fonts (`Browser:BlockMedia`, images too when no screenshot is asked for) and hosts on
  a built-in list of ad, tracking and consent services (`BlockAds`). The list is written for Crawlstone from public
  knowledge, about 150 hosts. Lists under GPL are not copied.
- **Navigation:** `GotoAsync` until `DOMContentLoaded`, then settle: no new network request for `Browser:SettleMs`, or
  the DOM's text length stable over two samples, at most `MaxSettleMs`. A page that never goes idle ends there. Then
  `waitForSelector`, then `waitForMs`, then actions, then content.
- **How long a page is waited for** (`Browsing/PagePatience`): no wait for `DOMContentLoaded` or for the next page is
  without end. A page by itself gets half of the time that is left, at most four fifths of what the caller's own waits
  leave; where the caller waits for an element (`waitForSelector` or an action's selector) it gets four fifths, and an
  action's own limit counts as four fifths too. `waitForMs` and `wait` actions still to come are taken off first; on
  another site the actions' times stop counting, their elements keep the four fifths until none will run. A page taken
  early is unfinished, warned of and not cached. A page on its way to an address that doesn't answer is stopped and
  read as it was, except while an action may have led there. An answer that breaks off is an error (502).
- **Refresh:** a `<meta http-equiv=refresh>` of up to 5 s is followed, as over HTTP. At once (0 s, by the tag or a `Refresh` header),
  at most five in a row, whatever the address; counted anew after an arrival an action led to. A page still at it is
  unfinished: a warning, never cached.
- **Flood** (`PageFlood`): past 10 million characters of messages, errors, addresses and request bodies, 20,000
  messages or 5,000 requests the page is ended with a 422.
- Dialogs are dismissed, pop-ups closed, `beforeunload` ignored. The main response gives status and headers; a
  client-side redirect uses the last main-frame response.
- **Content:** `page.ContentAsync()`; open shadow roots are serialized into the output through a script, and same-origin
  frames are inlined up to 5 with 1 MB each.
- **Deadline:** the lease has a hard limit of the remaining timeout plus 2 s. Past it, the context is closed; when
  that hangs, the process is recycled. A crashed tab is `Failed` and the ladder decides.

**Actions** run in order, each at most 30 s and inside the timeout.

| Action | Behavior |
|---|---|
| wait | a time, or a selector to become visible |
| click | first match, or all matches in order; scrolls into view; waits for a navigation it starts |
| type | focuses `selector` when given, then types into the focused element |
| press | key names of the DOM (`Enter`, `Control+A`) |
| scroll | by pixels, a viewport or to the end; with `selector` inside that element |
| screenshot | PNG or JPEG into `actions.screenshots` |
| scrape | HTML and URL at that moment into `actions.scrapes` |
| script | runs in the page's isolated world where the result allows it; the JSON result (at most 1 MB) into `actions.scripts` |
| pdf | the page as PDF into `actions.pdfs` |

A missing target fails the request with `unprocessable` and names the action by its position and selector. A caller's
script has no more rights than the page itself. It may end in `return`. A script that throws is told by the kind of
error and its line, never by its words, which can hold a secret. Chrome can send a script's own `fetch` POST again when
a connection breaks.

**Screenshots:** viewport or full page. Full page scrolls once through to load lazy images, caps the height at 16,384
px and says so in a warning. Stored as blobs with `Retention:FileHours`.

## 8. Proxies (`Features/Proxies`)

- **`ProxyEndpoint`:** `Id, Label, Scheme (Http, Https, Socks5), Host, Port, User, PasswordProtected, Country, Note,
  Enabled`. Commands `AddProxy`, `ImportProxies`, `ChangeProxy`, `EnableProxy`, `DisableProxy`, `RemoveProxy`.
  Duplicate host, port and user is refused.
- **`ProxySelector.Pick(host, country, excluded)`:** the sticky proxy of the host while it is healthy
  (`StickyMinutes`, renewed on use); otherwise among enabled proxies not resting for this host, matching country
  first, the one with the fewest running requests, then the longest unused. Stickiness is in memory, health in
  `ProxyHealth`.
- **Health:** `ProxyHealth { ProxyId, Successes, Failures, RestUntil, LastUsedAt, LastError }`, flushed every 10 s.
  `FailuresToRest` connection failures in a row rest the proxy for `RestMinutes`, doubled up to 2 h. A 407 rests it
  for an hour and shows "Rejected the credentials". A block by a site rests the pair of proxy and host for 30 minutes,
  not the proxy.
- **Probe:** a resting proxy is tested against `Proxies:TestUrl` when its rest ends.
- **`Proxies:Use`:** `blocked` (rungs of the ladder), `always` (every fetch starts at the proxy rung), `never`.
- Passwords are unprotected only when a connection is made and never logged.

## 9. HTTP rung

- Headers in the order a current Chrome sends them for a navigation (`User-Agent`, `Accept`, `Accept-Language`,
  `Sec-Fetch-*`, client hints), overridden by the caller's. HTTP/2 when offered.
- Redirects by hand, at most 10: guard, robots across hosts, drop `Authorization` and `Cookie` headers of the caller
  on another host, 303 and 302 become GET. A loop is `connection_failed` with a sentence. `<meta http-equiv=refresh>`
  up to 5 s counts as a redirect once.
- Reads at most `MaxBodyMegabytes` after decompression, counted while streaming; more is `too_large`.
- Content types: HTML and XHTML go through the judge; documents, plain text, JSON, XML and Markdown are `Ok` as they
  are; images, audio, video and archives are `unprocessable` at the header, body not read.
- HTTP/1.1 retry once when HTTP/2 fails with a protocol error.

## 10. Edge cases

- A URL that answers HTML to a browser and JSON to HTTP: `Accept` decides; what came is returned.
- A PDF behind a page that needs a browser: `GotoAsync` throws "Download is starting", which hands over to the HTTP
  rung with the page's cookies.
- `skipTls` in the browser: certificate errors ignored for that context only.
- Hosts with a trailing dot, upper case, punycode; `http://1.1`, `http://0x7f.1`, `http://2130706433`: normalized,
  then guarded.
- A site that keeps a connection open without sending: idle limit of 15 s between bytes.
- The caller cancels: contexts close, the gate's place is released, no attempt is recorded as a proxy failure.

## 11. Tests

Unit: planner table, judge per signature, guard ranges, robots cases of RFC 9309, selector. Integration on the test
site: each row of `70-testing.md` §3 under JavaScript, Blocking, Network. Gateway: tunnel, plain HTTP, WebSocket, bad
token, refusal, upstream HTTP and SOCKS5 with authentication, close on session end. Proxy rungs against the container
of `research/engine.md` §7, whose access log proves the path. Pool: crash (kill the process), hang, recycle under
load, no process left after the host stops.

## 12. Acceptance checks

1. A client-rendered page and a page that is fine only through the proxy both come back, with the attempts listed.
2. `70-testing.md` §6 rows 1 to 3 pass.
3. 200 browser scrapes in a row at 4 parallel: no failure, Chrome's memory at the end within 1.5 times that after 20, no
   leftover process.
4. Killing Chrome during a scrape fails or repeats that scrape only; the next one works.
