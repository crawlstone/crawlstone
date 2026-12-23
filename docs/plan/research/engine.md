# Engine research: fetch, browser, content, search, proxies

Date 2026-12-21. Machine: .NET SDK 11.0.101, Docker 29.9.3, Chrome for Testing 158.0.8127.88.
Markers: **[run]** verified by running here, **[docs]** read from documentation only, **[know]** background
knowledge, not checked. Probe code: `/tmp/claude-0/s/563217518452/scratchpad/engine-probe` (session scratch, not kept).

## 0. Versions

Latest stable on nuget.org at the date above. All ran on net11.0 unless marked.

| Package | Version | License | Target | Verdict |
|---|---|---|---|---|
| Microsoft.Playwright | 1.66.1 (12-18) | MIT | netstandard2.0 | use [run] |
| PuppeteerSharp | 26.3.0 (12-17) | MIT | net8/10, ns2.0 | alternative [run] |
| SmartReader | 0.13.0 (12-20) | Apache-2.0 | ns2.0/2.1 | use [run] |
| AngleSharp | 1.11.3 (12-21) | MIT | net8/10, ns2.0 | SmartReader needs ≥1.11.1, ReverseMarkdown ≥1.11.2; restore gave 1.11.2 |
| ReverseMarkdown | 6.5.1 (12-20) | MIT | net8/9/10, ns2.0 | use [run] |
| ReverseMarkdown.Readability | 1.0.0 (12-20) | MIT | (net10 lib used) | watch: 2 weeks old, ~300 downloads [run] |
| PdfPig | 0.1.16 | Apache-2.0 | net8/9, ns2.0 | use [run] |
| Tabula | 1.0.1 | MIT | depends PdfPig ≥0.1.14 | optional, PDF tables [run] |
| DocumentFormat.OpenXml | 3.5.1 | MIT | net8/10 | use [run] |
| Testcontainers | 4.17.0 | MIT | net8-10 | already pinned in `Directory.Packages.props` |
| TurnerSoftware.RobotsExclusionTools | 0.9.1 (2022) | MIT | net6, ns2.x | reject (section 5) [run] |

SearXNG is AGPL-3.0: run it unmodified as a separate container, call it over HTTP.

## 1. Browser: Playwright for .NET (recommended)

### Why, over PuppeteerSharp or raw CDP

| Point | Playwright 1.66.1 | PuppeteerSharp 26.3.0 | Raw CDP |
|---|---|---|---|
| Existing Chrome via `ExecutablePath` | yes, CfT 158 although it bundles 161 [run] | yes [run] | own process handling |
| Transport | pipe; no open port | websocket port (`--remote-debugging-port=0`) [run] | either |
| Driver | bundled Node, 147 MB + 14 MB package [run] | none, pure .NET | none |
| Interception sees redirect hops | **no** [run] | **yes**, and can abort a hop [run] | yes (`Fetch` domain) [run] |
| Proxy auth per context | `Proxy{Username,Password}` [run] | `page.AuthenticateAsync` per page [run] | `Fetch.authRequired` |
| Auto-wait, actions, selectors | full | good | none |
| Orphans | none seen | Chrome survived `Environment.Exit` without dispose [run] | yours |

Choose Playwright: actions and waiting for free, contexts, clean crash signals. Its one gap (redirects) is closed by
routing **all** browser traffic through Crawlstone's own egress proxy, which is needed anyway.

### Launch

```csharp
var pw = await Playwright.CreateAsync();          // starts the node driver; one per process
var browser = await pw.Chromium.LaunchAsync(new() {
    ExecutablePath = Environment.GetEnvironmentVariable("CHROME_PATH"), Headless = true });
var ctx = await browser.NewContextAsync(new() {   // one per request
    UserAgent = ua, ViewportSize = new() { Width = 390, Height = 844 }, IsMobile = true, HasTouch = true,
    Locale = "de-AT", ExtraHTTPHeaders = headers, IgnoreHTTPSErrors = skipTls,
    ServiceWorkers = ServiceWorkerPolicy.Block, AcceptDownloads = false,
    Proxy = new() { Server = gateway, Username = user, Password = pass } });
```

All options took effect (server saw UA, `Accept-Language`, extra header, `sec-ch-ua-mobile: ?1`; page saw 390x844
and touch) [run].

### What each hook sees [run]

| Traffic | `ctx.RouteAsync` | `ctx.Request` event | Note |
|---|---|---|---|
| Document, subresource, iframe (same origin) | yes | yes | abort ads/images with `route.AbortAsync()` |
| Redirect hop (301/302) | **no** | yes, afterwards (`RedirectedFrom`) | navigation and fetch both reached the "private" server |
| WebSocket | no | no | `page.WebSocket` observes; `ctx.RouteWebSocketAsync` can close it, server then got nothing |
| Service worker script and its fetches | yes | yes | script request used the **default** UA and no extra headers |
| With `ServiceWorkers = Block` | sw.js never fetched | | use it |

CDP `Fetch.enable` on a page session paused all three hops of `/redir → /redir2 → other host`, and `failRequest`
stopped the third before it left [run]. It is per target (popups, out-of-process iframes and workers need their own),
so treat it as a fallback, not the SSRF control.

### SSRF: enforce in an egress proxy, not in routing

- In-process forward proxy (HTTP + CONNECT): resolve, apply the address check of section 2, connect to the checked IP,
  then chain to the upstream pool proxy if any. Covers redirects, websockets, workers and DNS rebinding. It also gives
  Chrome SOCKS5-with-auth upstreams, which Chrome cannot do itself: `NewContextAsync` throws "Browser does not support
  socks5 proxy authentication" [run].
- Loopback and link-local do go through a context proxy: Playwright adds `<-loopback>` itself; the proxy log showed
  `dst 169.254.169.254:80` and `localhost` [run].
- **The gateway must refuse its own address.** A page requesting the proxy's own port made it loop (250 connections) [run].
- Also pass `--disable-quic` and `--force-webrtc-ip-handling-policy=disable_non_proxied_udp` [know], so UDP does not
  bypass the proxy. Add a test.
- Keep route interception for ad/media blocking only.

### Response facts

| Item | Behavior [run] |
|---|---|
| Main status | `GotoAsync` returns the final response; 404 does not throw |
| Redirect chain | `response.Request.RedirectedFrom` linked list |
| `ServerAddrAsync()` | real peer when direct; **the proxy's address when proxied**. Never use it as an SSRF check |
| Bad proxy password | `net::ERR_HTTP_RESPONSE_CODE_FAILURE` (not a 407 response) |
| Download navigation | throws "Download is starting"; route documents (PDF, DOCX) to the HTTP rung |
| Unsafe port | `net::ERR_UNSAFE_PORT` |

### Screenshots [run]

`new() { FullPage = true, Type = ScreenshotType.Jpeg, Quality = 80 }`. 1280x3232 test page: PNG 68 KB, JPEG q30 30 KB,
q80 36 KB, q100 392 KB. `Quality` with PNG throws ("unsupported for the png screenshots"), so drop it for PNG.

### Memory and recovery [run]

| State (PSS, all Chrome processes) | MB | processes |
|---|---|---|
| Idle browser | 333 | 11 |
| 1 context, small page | 360 | 12 |
| 5 contexts | 479 | 16 |
| 10 contexts | 625 | 21 |
| All closed | 355 | 11 |

About 30 MB per context for a trivial page; real sites are far more [know]. Plan 100-300 MB per concurrent page and a
semaphore, recycle the browser after N pages.

- Renderer crash (CDP `Page.crash`): `page.Crash` fires, the next call throws "Target crashed", browser stays connected.
- Browser killed: pending call throws `TargetClosedException`, `browser.Disconnected` fires, `IsConnected == false`, and
  `LaunchAsync` on the **same** `IPlaywright` works again. So: one holder that relaunches lazily on `!IsConnected`.

### Container (mcr.microsoft.com/dotnet/aspnet:11.0 = Ubuntu 26.04.1) [run]

1. **The published `.playwright/node/linux-x64/node` is mode 744.** As `USER $APP_UID`:
   `Win32Exception (13) ... Permission denied`. The current `Dockerfile` does `COPY --from=build /app ./` and then
   `USER $APP_UID`, so it will hit this once Playwright is referenced. Fix in the build stage:
   `RUN chmod a+x /app/.playwright/node/linux-x64/node`. A container test as the non-root user catches it.
2. The bare image lacks `libatomic.so.1` for the driver. With the current Dockerfile's apt list, libatomic is already
   present and Chrome 158 launched as non-root and took a screenshot. Listing `libatomic1` explicitly is safer.
3. `Microsoft.Playwright.Program.Main(["install","--with-deps","chromium"])` also works on 26.04 (image 2.3 GB). Not
   needed with `CHROME_PATH`.
4. `ChromiumSandbox` defaults to false. With `true` as non-root under default Docker seccomp: "Chromium sandboxing
   failed!"; it worked with `--security-opt seccomp=unconfined`. Keep the sandbox off and isolate the container, or ship
   a seccomp profile.
5. Publishing keeps only the Linux driver when a RID is set (`-r linux-x64`).

## 2. HttpClient / SocketsHttpHandler [run]

| Topic | Result |
|---|---|
| Decompression | `DecompressionMethods.All` = GZip, Deflate, Brotli, **Zstandard** (new in .NET 11); all four decoded; sends `gzip, deflate, br, zstd` |
| HTTP/2 | default request is 1.1. Set `Version = 2.0`, `VersionPolicy = RequestVersionOrLower` per request (or `DefaultRequestVersion`); got 2.0 direct, via HTTP CONNECT and via SOCKS5 |
| Redirects | `AllowAutoRedirect = false` returns 302 with `Location`; follow by hand, re-check scheme and host each hop, cap |
| Proxy schemes | `http`, `https`, `socks4`, `socks4a`, `socks5`, `socks5h` |
| Proxy auth failure | HTTP target: response 407. HTTPS target: `HttpRequestException` "tunnel request ... status code '407'". SOCKS5: "Failed to authenticate with the SOCKS server" |
| SOCKS DNS | `socks5://` sent the host name to the proxy (the proxy resolves) |
| Loopback with `WebProxy` | `localhost` went **to the proxy**, not bypassed |

### ConnectCallback and proxies

| Route | `ctx.DnsEndPoint` | `InitialRequestMessage` |
|---|---|---|
| Direct | target | the request |
| HTTP proxy, http target | **proxy** | GET target URL |
| HTTP proxy, https target | **proxy** | CONNECT, URI = proxy URI |
| SOCKS5 | **proxy** | GET target URL |

So pinning works **only for direct fetches**. Through a proxy the proxy resolves DNS: do a pre-flight resolve-and-check
in Crawlstone (best effort) and accept that the proxy is the network boundary. Do not install the public-IP callback on
proxied handlers, it would block a proxy on a private address.

### Pooling: one handler per (proxy URI + credentials)

One handler with an `IWebProxy` whose credentials changed between requests reused the open tunnel: the request with the
**wrong** password succeeded on the same connection. Sticky-session usernames would leak across requests. Cache
`SocketsHttpHandler` by `(uri, user, password hash)`, evict when idle, set `PooledConnectionLifetime` (about 2 min) so
DNS changes apply, `UseCookies = false`, `UseProxy = false` for direct (otherwise `HTTPS_PROXY` env applies).

### Address check (30 test vectors passed)

```csharp
static readonly IPNetwork[] V4 = [.. new[] { "0.0.0.0/8", "10.0.0.0/8", "100.64.0.0/10", "127.0.0.0/8",
    "169.254.0.0/16", "172.16.0.0/12", "192.0.0.0/24", "192.0.2.0/24", "192.88.99.0/24", "192.168.0.0/16",
    "198.18.0.0/15", "198.51.100.0/24", "203.0.113.0/24", "224.0.0.0/4", "240.0.0.0/4", "168.63.129.16/32" }
    .Select(IPNetwork.Parse)];
static readonly IPNetwork Global6 = IPNetwork.Parse("2000::/3");     // allow-list for IPv6
static readonly IPNetwork[] V6Special = [.. new[] { "2001::/23", "2001:db8::/32", "2002::/16", "3fff::/20" }
    .Select(IPNetwork.Parse)];
static bool IsPublic(IPAddress a)
{
    if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4();
    if (a.AddressFamily == AddressFamily.InterNetwork) return !V4.Any(n => n.Contains(a));
    return Global6.Contains(a) && !V6Special.Any(n => n.Contains(a));
}
static async ValueTask<Stream> Connect(SocketsHttpConnectionContext ctx, CancellationToken ct)
{
    var host = ctx.DnsEndPoint.Host;
    var ips = IPAddress.TryParse(host, out var lit) ? [lit] : await Dns.GetHostAddressesAsync(host, ct);
    if (ips.Length == 0 || !ips.All(IsPublic)) throw new HttpRequestException($"blocked address for {host}");
    var s = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
    try { await s.ConnectAsync(ips, ctx.DnsEndPoint.Port, ct); return new NetworkStream(s, true); }
    catch { s.Dispose(); throw; }
}
```

- Connects to the addresses it checked (no second lookup), so rebinding cannot slip in. TLS still uses the host name.
- Blocks `::1`, `fc00::/7`, `fe80::/10`, `::ffff:169.254.169.254`, `64:ff9b::/96` (NAT64), `fd00:ec2::254`,
  `100.100.100.200`, `192.0.0.192`. An IPv6-only host with NAT64 would need `64:ff9b::/96` handled by its embedded v4.
- `Uri` canonicalizes `2130706433`, `0x7f.1`, `017700000001`, `127.1` to `127.0.0.1`. `①②⑦.0.0.1` stays in `Host` but
  `IdnHost` is `127.0.0.1`: use `IdnHost`. Also allow only `http`/`https`, reject userinfo.
- Tests need an opt-in allow-list (loopback targets are blocked by design).

Also [know]: cap the **decompressed** body with a counting stream (compression bombs), set
`MaxResponseHeadersLength`, use `HttpCompletionOption.ResponseHeadersRead`, and feed AngleSharp the byte stream so
`<meta charset>` is honored (register `CodePagesEncodingProvider`).

## 3. HTML → markdown

Recommended pipeline: AngleSharp parse → absolutize URLs → SmartReader (`KeepClasses = true`) for `onlyMainContent`
→ Crawlstone preprocessing → ReverseMarkdown. Fall back to the cleaned full body when extraction is poor.

### SmartReader 0.13.0 [run]

```csharp
var r = new Reader(url, html) { KeepClasses = true };   // also: string uri, Stream, IHtmlDocument overloads
Article a = await r.GetArticleAsync(ct);
// Content, TextContent, Title, Byline, Excerpt, SiteName, Language, PublicationDate, FeaturedImage, IsReadable, Length
```

| Quirk | Effect |
|---|---|
| `KeepClasses` defaults false | strips `class="language-csharp"`: **code language is lost** |
| Class/id heuristics | `<h2 class="header">`, a `div.share-buttons.comment` with code, footers: removed silently |
| Relative URLs | resolved against the constructor URI (not same-page `#frag`) |
| Single-cell layout table | turned into `<p>` |
| Short or hub page | `IsReadable == false`, `Content` still returned and may include `<nav>`; Microsoft Learn hub page gave **90 chars** of markdown |
| Defaults | `CharThreshold` 500 (ja 175, zh 125, ko 300), `ContinueIfNotReadable` true, `MaxElemsToParse` 100000, `MaxInputChars` 20 MB |
| Own fetching | has static `ParseArticle(url)`, `GetImagesAsync`: never use, they bypass Crawlstone's SSRF rules |

Fallback rule: not readable, or extracted text < ~25 % of body text → convert the cleaned full body.

### ReverseMarkdown 6.5.1 (rewritten on AngleSharp; v5 samples and `IConverter` no longer apply) [run]

```csharp
var cfg = new Config { GithubFlavored = true, SmartHrefHandling = true, RemoveComments = true,
                       EscapeMarkdownLineStarts = true };          // "1\. ", "\# ", "\- "
cfg.Tables.CellListHandling = Config.TableCellListHandlingOption.InlineText;
cfg.Images.Base64Handling = Config.Base64ImageHandling.Skip;
cfg.Images.LazySrcFallback = true;                                 // data-src over a data: placeholder
cfg.Tags.Unknown = Config.UnknownTagsOption.Bypass;                // default PassThrough leaks raw HTML
var md = new Converter(cfg);
md.RegisterReader("kbd", new KbdReader());                         // the custom-converter hook

sealed class KbdReader : IMdReader                                 // ReverseMarkdown.Readers
{
    public void Read(IElement e, ReaderContext ctx) => ctx.Emit(new MdText($"`{e.TextContent}`"));
}
```

`ReaderContext`: `Emit(block|inline)`, `ReadChildren(node)`, `Open(container)`, `FlushImplicitParagraph()`,
`InTableCell`. Also `Parse()` → `MarkdownDocument` (DOM, `IMdVisitor`) → `Render()`; `Config.Html.ExcludeSelectors`,
`ElementFilters`, `Tags.Aliases`, `Tags.Replacer`, `Formatting.DefaultCodeBlockLanguage`.

| Input | Output | Fix in Crawlstone |
|---|---|---|
| **`<dl><dd>` with paragraphs, table, code** (Sphinx API docs) | whole `dd` on **one line**, table rows and ``` fences inline: unusable | register a pass-through reader for `dl`, `dt`, `dd` (below); fixed it |
| `colspan=2` header | header text repeated: `Name \| Name` | acceptable |
| `rowspan` | not expanded, later cells shift left into the wrong column | expand rowspan in the DOM first |
| nested table or list in a cell | raw `<table>`/`<ul>` HTML, even in GFM mode | `CellListHandling = InlineText`; unwrap layout tables |
| code block in a cell | ``` ``<br>`` soup | replace with inline code |
| table without header | first row becomes header | `TableWithoutHeaderRowHandling = EmptyRow` |
| `<caption>` | loose paragraph above | fine |
| code language | only `language-x` and `brush: x`; **not** `lang-py`, `data-language`, `highlight-python` on a parent | normalize to `class="language-x"` |
| fence inside code | escalates to ```` | fine |
| nested list | stray blank line after first item | cosmetic |
| `<dl>` simple | `- Term` / `    - Def` | covered by the reader |
| relative links, images | kept relative, no base-URL option | absolutize in the DOM |
| `javascript:` links | kept: `[js](javascript:void%280%29)` | strip |
| nav, form, svg, button text | text leaks ("Gosvg") | `ExcludeSelectors` |
| `sup`, `mark`, `details`, `kbd` | `^2^`, raw HTML (PassThrough) | custom readers |
| inline escaping | `a\*b`, `snake\_case`, `&lt;tag&gt;` | fine |

```csharp
foreach (var tag in new[] { "dl", "dt", "dd" }) md.RegisterReader(tag, new BlockReader());
sealed class BlockReader : IMdReader
{
    public void Read(IElement e, ReaderContext ctx)
    { ctx.FlushImplicitParagraph(); ctx.ReadChildren(e); ctx.FlushImplicitParagraph(); }
}
```

### Real pages [run] (default heuristics plus the config above, without the fixes)

| Page | SmartReader → ReverseMarkdown | ReverseMarkdown.Readability | Full body |
|---|---|---|---|
| Wikipedia "Web scraping" | 46.6k chars, ~150 ms | 52.3k | 68.4k |
| Microsoft Learn C# tour (hub) | **90 chars** | 5.6k, good | 4.8k |
| Python `json` docs | 36.5k | 34.2k | 37.9k |

Weak spots seen:
- Wikipedia: footnotes as `^[\[1\]](#cite_note-1)^`; Readability variant also kept "From Wikipedia, the free
  encyclopedia", maintenance banners as tables and 18 `[[edit](…)]` links.
- Python docs: `dl` collapse above; SmartReader output (without `KeepClasses`) had 0 fence languages; `[¶](#…)`
  permalinks on headings (strip `a.headerlink`); signatures become list items.

Crawlstone preprocessing checklist: absolutize, expand rowspan, normalize code language, remove `a.headerlink`,
`.mw-editsection`, `sup.reference` (option), `javascript:` hrefs, register the `dl` reader. Build a golden-file corpus.

**ReverseMarkdown.Readability** (`converter.ExtractMainContent(html, options)` → `Markdown, Title, Author, Published,
Language, WordCount, Diagnostics`; `ExtractOptions`: `BaseUrl`, `ContentSelector`, `RemoveSelectors`,
`KeepSelectors`): kept the language and the class="header" heading, handled the hub page. Too young to be the only
extractor; reasonable as a second candidate behind an interface.

## 4. Documents

### PdfPig 0.1.16 [run]

| Need | How | Result on a Chrome-printed test PDF |
|---|---|---|
| Plain text | `page.Text` | no spaces between lines ("ReportIntro"): never use |
| Quick text | `ContentOrderTextExtractor.GetText(page, true)` | good, incl. two columns (follows content-stream order) |
| Layout order | `NearestNeighbourWordExtractor` → `DocstrumBoundingBoxes` → `UnsupervisedReadingOrderDetector` | title, columns in order; every table cell its own block |
| Headings | block mean `Letter.PointSize` > 1.15 × most frequent size | found 22 pt and 15 pt; table text read 12 vs body 11, so keep the threshold |
| Tables | none built in; **Tabula** `ObjectExtractor.Extract(doc, 1)` + `SpreadsheetExtractionAlgorithm` (open with `ClipPaths = true`) | ruled 3x3 table exact. Borderless needs `BasicExtractionAlgorithm` [docs] |
| User password | `PdfDocumentEncryptedException`; `new ParsingOptions { Password = … }` works | |
| Owner password only | opens, `IsEncrypted == true` | |
| Scanned | 0 letters, 1 image: detect and return "no text layer" (no OCR) | |
| Not a PDF | `PdfDocumentFormatException` | |

Hyphenated line ends stay split (`hyphen- / ated`): de-hyphenate. Running headers and footers:
`DecorationTextBlockClassifier` [docs]. Run with a time and page limit.

### DocumentFormat.OpenXml 3.5.1 (DOCX) [run]

- Body: walk `MainDocumentPart.Document.Body.ChildElements` (`Paragraph`, `Table`; also `SdtBlock` in real files).
- Heading: `pPr.OutlineLevel`, else the style's `StyleParagraphProperties.OutlineLevel` (follow `BasedOn`). Style ids
  are localized (`berschrift1`), so never match `"Heading1"`.
- Lists: `NumberingProperties(NumberingId, NumberingLevelReference)` → `NumberingInstance` → `AbstractNum` → `Level`
  (`NumberingFormat == Bullet`, `StartNumberingValue`); keep own counters. Also honor `LevelOverride`, `numId = 0`.
- Tables: `TableRow`/`TableCell`, `GridSpan` for colspan, `VerticalMerge` for rowspan.
- Links: `Hyperlink.Id` → `HyperlinkRelationships`, or `Anchor`. Walk `InsertedRun`, skip `DeletedRun`.
- Images: `Drawing` → `Blip.Embed` → `GetPartById` → `ImagePart`; alt text in `DocProperties.Description` [know].
- `Hyperlink` clashes with `UglyToad.PdfPig.Content.Hyperlink`: alias it.
- Best path: emit HTML from DOCX and reuse the HTML → markdown converter. Cap zip entry sizes.

## 5. robots.txt and sitemaps

### Library or own: write own (~80 lines) [run]

RFC 9309 test cases: own parser **11/11**, TurnerSoftware 0.9.1 **9/11** (a longer `Allow: /a/b` did not beat
`Disallow: /a`; a second group for the same agent was not merged). `Robots.Txt.Parser` 1.0.0 (net10, 2026-01) and
`Toimik.RobotsProtocol` 0.6.1 were not evaluated.

| Rule (RFC 9309 [docs]) | Implementation |
|---|---|
| Group choice | all groups naming the product token (case-insensitive), merged; else `*`; consecutive `user-agent` lines share a group |
| Match | from path start, `*` any run, trailing `$` end anchor; **longest pattern wins**, tie → allow; empty `Disallow` = no rule |
| Encoding | compare percent-encoded: non-ASCII to `%XX`, upper-case existing escapes |
| `/robots.txt` | always allowed |
| 2xx | parse |
| 3xx | follow ≥ 5 hops (SSRF-checked), more = unavailable |
| 4xx | "unavailable": allow all. Treat 429 as unreachable [know] |
| 5xx, network error | "unreachable": disallow all; after ~30 days may allow or use stale copy |
| Cache | ≤ 24 h unless unreachable |
| Size | parse at least 500 KiB; read `500 * 1024` and ignore the rest |
| `Crawl-delay` | not in the RFC; honor per group, clamp (for example 30 s) |
| `Sitemap:` | global, any position |

Match without regex (hostile patterns backtrack):

```csharp
static bool Matches(string pattern, string path)
{
    var anchored = pattern.EndsWith('$');
    var parts = (anchored ? pattern[..^1] : pattern).Split('*');
    if (!path.StartsWith(parts[0], StringComparison.Ordinal)) return false;
    var pos = parts[0].Length;
    for (var i = 1; i < parts.Length; i++)
    {
        if (anchored && i == parts.Length - 1)
            return path.Length - parts[i].Length >= pos && path.EndsWith(parts[i], StringComparison.Ordinal);
        var at = path.IndexOf(parts[i], pos, StringComparison.Ordinal);
        if (at < 0) return false;
        pos = at + parts[i].Length;
    }
    return !anchored || pos == path.Length;
}
```

### Sitemaps [run for parsing]

- `XmlReader` streaming with `DtdProcessing.Prohibit`, `XmlResolver = null`, `MaxCharactersInDocument` (50 MB). A DTD
  threw, as wanted.
- Gzip by magic bytes `1f 8b` (a `.xml.gz` served without `Content-Encoding`); wrap in `GZipStream`.
- `sitemapindex/sitemap/loc` → recurse with depth and count limits; `urlset/url/loc`; trim `loc` (whitespace is common).
- `lastmod`: `DateTimeOffset.TryParse` rejects `"2026"`. Use `TryParseExact` with `yyyy`, `yyyy-MM`, `yyyy-MM-dd`,
  `yyyy-MM-ddTHH:mmK`, `…:ssK`, `…:ss.FFFFFFFK`, `AssumeUniversal`.
- Protocol limits 50 000 URLs / 50 MB [know]. Also accept plain-text sitemaps and RSS/Atom [know].

## 6. Search providers

### SearXNG `searxng/searxng:2026.12.20-7338ddb46` [run]

`GET /search?q=…&format=json` (POST also).

| Param | Values |
|---|---|
| `q` | required; empty → 400 |
| `categories` | `general`, `news`, `images`, …; unknown → silently general |
| `engines` | names; a disabled, inactive or unknown name is **silently replaced by the default engines** |
| `language` | `de-AT`, `en`, `all`, `auto` |
| `pageno` | 1.. |
| `time_range` | `day`, `week`, `month`, `year`; other → 400; engines without support are skipped |
| `safesearch` | 0, 1, 2 |

Response: `query, results[], answers[], corrections[], infoboxes[], suggestions[], unresponsive_engines[]`
(`[[engine, reason]]`; reasons seen: `CAPTCHA`, `access denied`, `too many requests`, `HTTP error`, `timeout`,
`parsing error`, prefixed `Suspended: ` while banned). No `number_of_results` value was returned, no total.

Result: `url, title, content, engine, engines[], positions[], score, category, template, publishedDate (often null),
thumbnail, img_src, parsed_url`. Images also: `thumbnail_src, resolution ("1500×1000"), img_format, source`.
`score` orders results; there is no rank across pages, so assign `position` in Crawlstone.

**Failure is HTTP 200 with zero results and a filled `unresponsive_engines`.** Treat that as provider failure and
trigger fallback (Brave, Serper).

Engine health from this cloud egress IP (one short sample; datacenter IPs differ):

| Answered | Failed | Inactive by default |
|---|---|---|
| `google cse` (default, 20), `bing` (10), `yandex` (10), `mwmbl` (24-66), `wiby` (12), `naver`, `bing news`, `bing images`, `brave.images`, `brave.news` (50), `duckduckgo news`, `google cse images`, `pinterest` | `brave` web (429), `qwant` (denied), `wikidata` (denied), `wikipedia` (429), `yahoo`, `yep`, `seznam`, `google` (one answer, then denied), `google news` (denied), `reuters`, `wikinews` | `mojeek`, `startpage` (proof-of-work captchas), `marginalia` (needs API key) |

`duckduckgo` was intermittent (CAPTCHA, later 10 results). Default general engines in this image: `google cse`,
`duckduckgo`, `wikipedia`, plus helpers; `bing`, `yandex`, `mwmbl`, `wiby`, `brave` are off. Recommendation: enable
`bing`, `mwmbl` in `settings.yml`; consider `yandex` only if the owner accepts it.

Working `settings.yml` (current `deploy/searxng/settings.yml` is compatible; differences are optional):

```yaml
use_default_settings: true
general:
  instance_name: crawlstone-search
  contact_url: "https://example.org/crawlstone"   # else: "wikipedia engine requires general.contact_url"
server:
  limiter: false
  public_instance: false
  image_proxy: false
search:
  formats: [html, json]                       # without json: 403
outgoing:
  request_timeout: 5.0
  max_request_timeout: 10.0
engines:
  - { name: bing, disabled: false }
  - { name: mwmbl, disabled: false }
```

Compose that reached `healthy` and answered JSON 200:

```yaml
  searxng:
    image: searxng/searxng:2026.12.20-7338ddb46
    environment:
      SEARXNG_SECRET: ${SEARXNG_SECRET:?set it}
      GRANIAN_HOST: "0.0.0.0"   # default "::" crashed: Address family not supported (os error 97)
    volumes: ["./searxng/settings.yml:/etc/searxng/settings.yml:ro"]
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/healthz"]
      interval: 5s
      timeout: 3s
      retries: 10
```

- `secret_key`: `SEARXNG_SECRET` overrides it; without either the container exits 1 ("secret_key is not changed").
- Limiter: with `limiter: true` and no Valkey it logs "The limiter requires Valkey" and does nothing. Keep it off and
  keep SearXNG on an internal network. Non-browser clients were served.
- `docker-compose.yml` has a default secret `crawlstone-development-only`: fine for dev, require it in production.
- Behind a TLS-inspecting proxy (only this sandbox): engines use curl_cffi; `outgoing.verify` was not enough, the CA had
  to replace `/etc/ssl/certs/ca-certificates.crt`, plus `outgoing.proxies`.

### Brave Search API [docs]

| Item | Value |
|---|---|
| Endpoint | `GET` (or POST) `https://api.search.brave.com/res/v1/web/search`; also `/news/search`, `/images/search` [know] |
| Auth | header `X-Subscription-Token` (no key: 422 [run]) |
| Params | `q` (≤600 chars, 75 words), `count` 1-20 (20), `offset` 0-9 (page index), `country` (`US`), `search_lang` (`en`), `ui_lang`, `safesearch` off/moderate/strict, `freshness` `pd`/`pw`/`pm`/`py`/`YYYY-MM-DDtoYYYY-MM-DD`, `spellcheck`, `text_decorations` (set false), `result_filter`, `extra_snippets` |
| Response | `query{original, altered, more_results_available}`, `web.results[]{title, url, description, age, page_age, language, thumbnail, extra_snippets}`, `news.results[]{title, url, description, age, source, thumbnail}` |
| Errors | 422 bad token, 429 `RATE_LIMITED` / `QUOTA_LIMITED`; body `{type:"ErrorResponse", error:{status, code, detail}}` |

### Serper [docs; third-party OpenAPI file at apis.io, not the vendor's]

| Item | Value |
|---|---|
| Endpoint | `POST https://google.serper.dev/search` (also `/news`, `/images` [know]); no key: 403 [run] |
| Auth | header `X-API-KEY`, JSON body |
| Params | `q`, `gl` (`us`), `hl` (`en`), `num` (10, ≤100), `page` (1), `tbs` `qdr:h|d|w|m|y`, `autocorrect` |
| Response | `searchParameters`, `organic[]{title, link, snippet, position, date, sitelinks}`, `knowledgeGraph`, `answerBox`, `peopleAlsoAsk[]`, `relatedSearches[]`; news: `title, link, snippet, date, source, imageUrl`; images: `title, imageUrl, imageWidth, imageHeight, thumbnailUrl, source, domain, link` |
| Free tier | 2 500 queries (vendor home page) |

### Keyless alternatives, one request each from this IP [run]

| Endpoint | Result | Use |
|---|---|---|
| `en.wikipedia.org/w/api.php?action=query&list=search` and `/w/rest.php/v1/search/page` | 200 JSON | Wikipedia only |
| `api.mwmbl.org/api/v1/search/?s=` | 200 JSON, 61 hits | small index, weak |
| `wiby.me/json/?q=` | 200 JSON (`URL, Title, Snippet`) | small-web only |
| `hn.algolia.com/api/v1/search?query=` | 200 JSON | Hacker News only |
| `bing.com/search?format=rss&q=` | 200, 10 relevant items | unofficial, terms unclear |
| `news.google.com/rss/search?q=` | 200, 100 items | unofficial; links are Google redirects [know] |
| `lite.duckduckgo.com/lite/?q=` | 200, 10 results | HTML scraping, fragile |
| `html.duckduckgo.com/html/?q=` | **202 bot challenge** (`anomaly.js`) | no |
| `api.duckduckgo.com/?format=json` | 200 | instant answers only, not search |
| `mojeek.com/search` | 403 "automated queries" | no |
| Marginalia `public` key (both hosts) | 403 | needs own key |
| `search.brave.com/search` | 429 | no |
| `startpage.com/sp/search` | 200 but Anubis challenge page | no |

No keyless web search is reliable enough to promise. Ship SearXNG as default plus Brave/Serper adapters.

## 7. Authenticated forward proxy for tests

**Pick `gogost/gost:3.3.3`** (87 MB, MIT): HTTP, HTTPS and SOCKS5 with auth from one command line, JSON logs [run].
(`latest` is a nightly dev build; pin the tag.)

```bash
gost -L "http://puser:ppass@:8080" -L "socks5://puser:ppass@:1080" -L "https://puser:ppass@:8443"
```

```csharp
var proxy = new ContainerBuilder("gogost/gost:3.3.3")
    .WithCommand("-L", "http://puser:ppass@:8080", "-L", "socks5://puser:ppass@:1080")
    .WithPortBinding(8080, true).WithPortBinding(1080, true)
    .Build();                                                    // API shape [know], not compiled
var (stdout, _) = await proxy.GetLogsAsync();                    // assert on a ">-<" line
```

One line per forwarded connection:
`{"msg":"127.0.0.1:36980 >-< 192.0.2.2:18111","handler":"http","user":"puser","dst":"192.0.2.2:18111",…}`
Assert a line with `user == puser` and `dst == target`. Wrong password logs `"authentication failed"` and HTTP gets
`407 Proxy-Authenticate: Basic realm="gost"`. The log is written when the connection ends: poll with a deadline and
close the handler first. Targets must be reachable from the proxy container (`host.testcontainers.internal` or a shared
network), and Crawlstone's SSRF check needs the test allow-list.

Alternative `ubuntu/squid:7.2-26.04_stable` (300 MB) [run]: needs `squid.conf` + apr1 passwd file
(`auth_param basic program /usr/lib/squid/basic_ncsa_auth /etc/squid/passwd`); `logformat t %un %>Hs %rm %ru` gives
`puser 503 GET http://192.0.2.2:18898/abc` and `- 407 GET …`, but no SOCKS. `tarampampam/3proxy` (10 MB) and
`vimagick/tinyproxy` (2021) were pulled, not tested.

## 8. Block and challenge detection (escalation signals)

Run on the HTTP rung result; the same function judges the browser result.

| Source | Status | Header | Body / cookie markers | Basis |
|---|---|---|---|---|
| Cloudflare challenge | 403/503 | **`cf-mitigated: challenge`** | `<title>Just a moment...`, `/cdn-cgi/challenge-platform/`, `_cf_chl_opt` | header [docs], body [know] |
| Cloudflare block | 403/429 | `server: cloudflare`, `cf-ray` | "Attention Required!", "error code: 1020" | [know] |
| AWS WAF | **202** challenge, **405** captcha | `x-amzn-waf-action: challenge\|captcha` | `awswaf.com` script | header [docs] |
| DataDome | 403 | `x-datadome`, cookie `datadome` | `var dd={`, `geo.captcha-delivery.com`, `ct.captcha-delivery.com` | [know] |
| Akamai | 403 | `server: AkamaiGHost`; cookies `_abck`, `bm_sz` | "Access Denied" + "Reference #" | [know] |
| PerimeterX / HUMAN | 403 | cookies `_px3`, `_pxhd` | `_pxAppId`, `id="px-captcha"`, `captcha.px-cdn.net` | [know] |
| Imperva | 403/200 | `x-iinfo`, cookie `incap_ses_*` | `_Incapsula_Resource`, "Incapsula incident ID" | [know] |
| Anubis (proof of work) | 200 | | `id="anubis_challenge"` | [run] startpage |
| DuckDuckGo | 202 | | `anomaly.js`, `id="challenge-form"` | [run] |
| Generic rate limit | 429, 503 | `retry-after` | | back off, then proxy |
| Network filter | 403 text | | "automated queries", "unusual traffic" | [run] mojeek |

Rules to avoid false positives:
- A cookie or CDN header alone is not a block (`cf-ray`, `_abck`, `datadome` appear on normal pages). Require a bad
  status, a challenge header, or a marker **and** little visible text (< ~200 words).
- "enable JavaScript" in `<noscript>` is common on good pages: count it only when visible text is short.
- Empty SPA shell: HTML 200, `<script>` present, body text (without script/style/noscript) < ~200 characters, or an
  empty `#root`, `#app`, `#__next`, `#__nuxt`, `app-root` → browser rung, not proxy.
- Ladder: JS shell or JS challenge → browser; 403/429 or a challenge that survives the browser → proxy; 404/410 and
  other 4xx → stop. Captchas are not solved: report "blocked" with the vendor in the result.

Thresholds are starting values: put them in settings and tune with fixtures.

## Open items

- Not run: WebRTC/QUIC bypass flags, Testcontainers gost fixture, Brave and Serper with keys, borderless PDF tables,
  DOCX images, real-world DOCX and PDF corpora, `Robots.Txt.Parser` and `Toimik` against the RFC cases.
- SearXNG engine health was sampled once from a shared cloud IP; make the engine list a setting.
