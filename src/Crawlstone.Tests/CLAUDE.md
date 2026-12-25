# Traps: tests of the dashboard and the product

Read the `CLAUDE.md` beside the feature's code too.

- The hosts are the real `Program`, in Development with the fake admin unless a fixture says otherwise. The Engine shows
  no internals here.
- The host asks real DNS. Use `127.0.0.1` or `localhost` (`TestSite`), never a made-up or real name.
- Test a page's content with bUnit. Nothing is prerendered, so a host test doesn't see it.
- bUnit refuses registrations after the first resolved service. Register in `InitializeComponentServices`.
- On a page that renders again by itself, take the component's `ReferenceId`, and search and click within one
  `InvokeAsync`.
- Start a host with `TestHost`, never `AlbaHost.For`, which keeps ended hosts in memory.
- The injected clock stands still. Call `MomentPasses()` between two changes, or they have no order.
- Measure cost with `ThreadWork` in the `AloneCollection`, never with the clock.
- `FixtureBase` empties `Crawlstone:Proxies:TestUrl`. With a test page, a made-up proxy fails its first test and rests.
- In `Features.Activity` write `System.Diagnostics.Activity` in full.
