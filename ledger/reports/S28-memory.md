# S28, first part: the memory of the suite

Measured on `97f0e2cf` in `/home/user/crawlstone-S28mem`, slot 2, 2026-12-23. Nothing is fixed or committed. The probe, the trial fixes and two
prototypes are in `S28-memory.patch` beside this file (also uncommitted in that worktree).

## Verdict: (b), the tests keep it. No leak found in production

Three causes, and they add up:

1. **Ended hosts stay alive** through a timer of ASP.NET's rate limiting middleware that nobody can stop. About 8 MB a host.
2. **21 hosts of `WrongSettingTests` are never disposed, and each exports metrics.** Every one of them collects the instruments of every host
   the process starts later. This multiplies with cause 1 and is what makes gigabytes.
3. **A peak, not a leak:** `HostileDocuments.PackedWord(210)` builds 220 million spaces as strings. One class alone peaks at 3.5 GB.

Managed or native: the growth is managed heap. Native memory (RSS minus committed heap) was 0.4 to 0.9 GB in the runs over 60 s, with and
without the fixes. Chrome and the document readers are processes of their own and not in these figures. The test host runs workstation GC; its settings are not
the cause, since what stays survives a forced, compacting full GC.

## Evidence

### Hosts alive after their end

Each row is one process, `-namespace 'Crawlstone.Tests.<ns>*'`, `DOTNET_GCHeapHardLimit` 3 GB. Heap in MB after three forced compacting GCs at the
end of the run, once every fixture is disposed. "Limiter" replaces `app.UseRateLimiter()` by a small middleware of our own. "Hosts" counts
every `IHost` built, the test sites included (a weak reference per `HostBuilt` event).

| Namespace | hosts alive now | heap now | hosts alive, limiter | heap, limiter |
|---|---|---|---|---|
| Infrastructure | 80 of 87 | 2,366 | 25 of 87 (22 never disposed) | 831, then 46 once those 22 were disposed |
| Features.Jobs | 22 of 22 | 821 | 2 | 322 |
| Features.Proxies | 5 of 5 | 714 | 2 | 309 |
| Features.Compat | 9 of 9 | 617 | 2 | 471 |
| Features.Mapping | 2 of 2 | 362 | 0 | 175 |
| Features.ApiKeys | 33 of 33 | 179 | 2 | 78 |
| Security | 16 of 27 | 155 | 4 | 87 |
| Features.Scraping | 14 of 14 | 146 | 0 | 36 |
| Features.Settings | 14 of 14 | 110 | 4 (1 never disposed) | 61, then 48 |

What is left in Compat is the shared `ArrayPool<byte>`: a dump shows 407 MB of `byte[]` in sizes of powers of two, and the 32 MB one I
followed hangs in `SharedArrayPool`. I take the rest of Jobs, Proxies and Mapping for the same, not dumped. The pool is bounded and gives back with time.

In the dump of Settings (14 of 14 alive): 14 `WebApplication`, 14 `ServiceProvider`, 12 `DocumentStore`, 12 `WolverineRuntime`. In that of Infrastructure
(80 alive): 80, 80, 61 and 59, with 63 `PoolingDataSource`.

### The multiplication

| Classes in one process | heap at the end |
|---|---|
| `WrongSettingTests` | 246 MB |
| `ShutdownTests` (24 hosts) | 135 MB |
| both | **1,908 MB** |
| both and `KeyRotationTests` | 2,491 MB |

In the dump of Infrastructure, 2,006 of 2,463 MB are 11,359 `OpenTelemetry.Metrics.MetricPoint[]` (144 KB each) with their index (32 KB each).
The threads show 21 metric and 21 span exporters still running. 21 is the number of `WrongSettingTests` cases that get as far as a built host.

### The four trials on Infrastructure (556 tests, all green)

| Trial | hosts alive | heap at the end | peak RSS |
|---|---|---|---|
| none | 80 of 87 | 1,534 to 2,534 | 3,044 to 3,316 |
| failed starts disposed | 59 | 291 | 1,085 |
| limiter | 26 | 851 | 2,542 |
| both | 7 | **85** | **970** |

### The halves, without forced GCs, under the suite lock

| Half | Trial | Result |
|---|---|---|
| `Features*` | none | stopped by me at 5.0 GB RSS after some 50 s |
| `Features*` | limiter, failed starts | passed 5.0 GB RSS after some 60 s, only 11 of 38 hosts alive: the peak of cause 3 |
| `Features*` | small documents only | 5,072 tests, 0 failed; peak 4.2 GB; at the end 1,048 MB heap, 112 of 512 hosts |
| `Features*` | all three | 5,072 tests, 0 failed; **peak 3.3 GB; 84 MB heap at the end, 2 of 512 hosts** (the one failed start in `StoredSettingsTests` disposed by the probe) |
| the rest | all three | peak **1.2 GB**, 112 MB heap at the end; 2,171 tests, 3 failed: the convention tests, on my probe's `Task.Delay`, `Thread.Sleep` and `HttpRegistration` |

`DocumentReadingTests` alone, 41 of 41 green both times: peak 3,473 MB now, 974 MB when the spaces are written into the zip in blocks.

F29's 9.8 GB fits: some 0.14 GB of metric points for each ordinary host (from the table above) that starts after `WrongSettingTests`, plus 8 MB
a host, plus the 3 GB peak. That sum is an inference; I did not run the whole suite in one process, as the brief says.

## The root chains (`dotnet-dump`, `gcroot`)

**Cause 1.** `UseRateLimiter()` at `src/Crawlstone/Infrastructure/Http/HttpRegistration.cs:43`. The constructor of ASP.NET's
`RateLimitingMiddleware` always creates an endpoint limiter, whether or not there is a policy, and never disposes it (decompiled from the 11.0
shared framework). Its heartbeat ticks every 100 ms for good:

```
TimerQueue > TimerQueueTimer > RateLimiting.TimerAwaitable > state machine of DefaultPartitionedRateLimiter
  > ExecutionContext > AsyncLocal > HostFactoryResolver+HostingListener > DeferredHostBuilder
  > the fixture's configure delegate > the fixture > AlbaHost > TestServer > the whole host
```

11 such timers at the end of Settings, 37 at the end of Infrastructure. Cutting the `AsyncLocal` should not be enough: the limiter's partitioner is a method of the
middleware, which holds the pipeline.

**Cause 2.** `src/Crawlstone.Tests/Infrastructure/Hosting/WrongSettingTests.cs:52`, with `OTEL_EXPORTER_OTLP_ENDPOINT` set at `:79`.
`WebApplicationFactory.CreateHost` builds the host, then starts it; when the start throws, nobody has the host and nobody disposes it. Its
exporter threads and its `MeterProvider` live on, and a `MeterProvider` listens to every meter of the process whose name fits. Two more failed
starts leak a host without an exporter, some 8 MB each: `Infrastructure/DataProtection/KeyRotationTests.cs`
(`Given_A_New_Certificate_Without_The_Old_One...`, through `CertifiedHosts.cs:15`) and `Features/Settings/StoredSettingsTests.cs:223`
(through `SettingsFixture.cs:37`).

**Cause 3.** `src/Crawlstone.Tests/Features/Content/Documents/Support/HostileDocuments.cs:65-66`; also `DocumentReadingTests.cs:258`. The dump at the
peak holds two strings of 440 MB and a `char[]` of 537 MB.

## Is there a leak in production?

None found. One Crawlstone (Development, server GC, slot 2) under six equal rounds, each 400 scrapes over 8 hosts, 16 screenshots in Chrome, a crawl of 150
pages and 40 dashboard circuits (8 pages, 5 times). Live heap by `dotnet-gcdump`, which collects first:

| | start | round 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|---|
| live heap, MB | 25.9 | 39.8 | 39.4 | 40.9 | 41.2 | 39.2 | 42.7 |
| objects, thousands | 247 | 302 | 302 | 302 | 302 | 302 | 302 |
| RSS, MB | 450 | 580 | 566 | 562 | 569 | 571 | 561 |

Every request answered 200 and the crawl was complete. Between round 1 and 6 no type of Crawlstone's grew; the largest growth was 138 strings.

- Cause 1 exists in production once per process: one timer of 100 ms, for the life of the process. Not a leak.
- Cause 2 does not exist there: `CrawlstoneStart.RunHostAsync` disposes an app that did not start.
- With an OTLP endpoint one host holds 95 metrics, some 17 MB, and stayed at 59 MB live over two rounds.

## Recommended fix, smallest first

1. **Failed starts (tests).** `FailingStartFactory : WebApplicationFactory<Program>` that disposes the host when `Start` throws, used in
   `WrongSettingTests`. The prototype is in the patch: 35 of 35 green, 0 of 21 hosts alive, heap 18 MB instead of 246. Use the same way for the two
   failed starts that go through Alba; those two are not tried.
2. **The limiter.** Replace `app.UseRateLimiter()` by a small middleware that asks `RequestLimiter` itself, in `Features/ApiKeys/`. The one in the patch is a
   trial in `HttpRegistration.cs` and breaks the structure convention there. `RequestLimiter` and `RequestLimiting` hold all the
   behaviour already, and `RequestLimitTests` covers it (the ApiKeys namespace was green with the trial). This touches the product to cure the tests. What it costs: the framework's
   `aspnetcore.rate_limiting.*` metrics go, and `[EnableRateLimiting]` policies would no longer work; the code uses none. The other way,
   disposing the private `_endpointLimiter` by reflection from the fixtures, leaves the product alone but breaks silently with a new framework.
3. **The documents (tests).** `WordPackage` writes the spaces in blocks of 1 MB, as `RawPdf.cs:97` does. In the patch as a trial.

**The test that proves it:** `EndedHostTests` in the patch starts and ends three hosts and expects that nothing keeps them but, for a moment,
the last. Today it fails (2 of 2 alive), with the limiter replaced it passed 4 of 4 runs. It should stand in the `AloneCollection`, since it collects
the whole heap; I ran it only by itself. For cause 2 the same assertion on a host whose start failed.

## Paths a fix would touch

- `src/Crawlstone/Infrastructure/Http/HttpRegistration.cs`, `src/Crawlstone/Features/ApiKeys/` (`ApiKeysRegistration.cs:36`, `RequestLimiting.cs`, a middleware)
- `src/Crawlstone.Tests/Infrastructure/Hosting/WrongSettingTests.cs`, a `FailingStartFactory` and `EndedHostTests` beside it
- `src/Crawlstone.Tests/Infrastructure/DataProtection/Support/CertifiedHosts.cs`, `src/Crawlstone.Tests/Features/Settings/Support/SettingsFixture.cs`
- `src/Crawlstone.Tests/Features/Content/Documents/Support/HostileDocuments.cs`, `WordPackage.cs`, `Documents/DocumentReadingTests.cs`
- a trap line in `src/Crawlstone.Tests/CLAUDE.md`

## Still uncertain

- **The whole suite in one process with the fixes was not run.** The halves peaked at 3.3 and 1.2 GB; the next builder should run it once.
- The 3.3 GB that remain in `Features*` come early, when several classes with large inputs run at once. I did not follow them further.
- A few hosts stay at the end of a run even with the fixes (2 to 8 of up to 512). In one small run they went within seconds; in others they stayed. Their
  number did not grow with the number of hosts. Their root is not named.
- The heap of Infrastructure without fixes varied between 1.5 and 2.5 GB from run to run. The exporters see only the meters alive while they run, so the order of the
  classes probably decides; not checked.
- Production: six rounds in some four minutes, small pages, Development. Not tried: hours, large pages, proxies, search, the language model, webhooks, a browser that
  vanishes without closing its circuit.
- The Browsing tests were measured with forced GCs only (peak 1.0 GB, 10 of 332 hosts alive), not with the fixes in a run of their own.

## How to repeat

```bash
cd /home/user/crawlstone-S28mem && git apply ledger/reports/S28-memory.patch   # on a clean checkout
dotnet build src/Crawlstone.Tests -v q -clp:ErrorsOnly
S28_PROBE=/tmp/x.probe S28_GC=1 S28_EVERY=10 S28_FIX=rl,start,enddispose,pack DOTNET_GCHeapHardLimit=0xC0000000 \
  CHROME_PATH=/opt/pw-browsers/chromium src/Crawlstone.Tests/bin/Debug/net11.0/Crawlstone.Tests -namespace 'Crawlstone.Tests.Infrastructure*'
```

`/tmp/x.probe` gets the samples and `/tmp/x.probe.hosts` each host with the test that started it. `S28_FIX` takes `rl` (limiter), `start` (failed starts of
`WrongSettingTests`), `pack` (documents) and `enddispose` (every host still undisposed at the end); leave it empty for the state of `main`. The patch already holds
`FailingStartFactory`, which came after the tables above. A file `/tmp/x.probe.hold` keeps the process for `dotnet-dump`
(`dotnet-dump`, `dotnet-gcdump` 11.0.756701 from NuGet). The patch is for measuring only: the probe breaks the conventions of the tests.
