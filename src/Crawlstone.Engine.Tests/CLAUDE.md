# Traps: the Engine's tests

Read the `CLAUDE.md` beside the feature's code too.

- The hosts are the Engine alone, in Production. Without a key every path answers 401, a test's own endpoint included.
- Replace services with `ConfigureServices`. `ConfigureTestServices` silently does nothing here.
- The host resolves only the names of its test site. For a second host take `Site.NewHost()` or copy the resolver,
  allowed hosts and empty proxy of `FixtureBase`.
- Start a host with `TestHost`, never `AlbaHost.For`, which keeps ended hosts in memory.
- The injected clock stands still. Call `MomentPasses()` between two events, or they have no order.
- Measure cost with `ThreadWork` in the `AloneCollection`, or memory, for a page and a larger one, never with the clock.
  `ThreadWork.Within` tells whether work ends at all.
- A scrape's time includes Chrome's first start. If a test gives it few seconds, start Chrome first as `ActionFixture`
  does, or hold the clock with `StalledReader`.
- Prove a new search for secrets with `Planted`: one that can't find a planted secret proves nothing.
- A test page that fetches a refused address with `no-cors` sees an opaque answer, the gateway's own 403, not an error.
- A type a test appends as an event is no document any more for that host.
- `TrustedCertificate` needs libc's `setenv`: OpenSSL doesn't see `Environment.SetEnvironmentVariable`.
- `FixtureBase` empties `Crawlstone:Proxies:TestUrl`. With a test page, a made-up proxy fails its first test and rests.
- In `Features.Activity` write `System.Diagnostics.Activity` in full.
