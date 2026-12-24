# Traps: the dashboard's and the product's tests

A test of one feature also meets the traps of that feature, in the `CLAUDE.md` beside its code. This project has its own
helpers and references no other test project; what reads alike in another one is not kept equal.

- What asks of a key or an API path belongs in `Crawlstone.Engine.Tests`; here is what asks of a page, a session or the
  whole product. The Engine shows no internals here: take the public way.
- The hosts here are the real `Program`, in Development with the fake admin unless a fixture says otherwise. The host
  asks real DNS: name `127.0.0.1` or `localhost` (`TestSite`), never a made-up or a real host.
- `FixtureBase` empties `Crawlstone:Proxies:TestUrl`. With a test page, a made-up proxy fails its first test and rests.
- bUnit refuses registrations after the first resolved service: register in `InitializeComponentServices` and resolve
  after it.
- bUnit writes `blazor:elementReference` only into the render that made the element. On a page that renders again by
  itself, as when its list arrives, take `ReferenceId` of the component, and search and click within one `InvokeAsync`.
- Pages are not prerendered, so a host test sees no page content: test a page's content with bUnit.
- A test of cost measures its own thread's work without the garbage (`ThreadWork`) in the `AloneCollection`, never the
  clock.
- The tests have the namespace `Crawlstone.Tests.Features.Activity`: name the span type `System.Diagnostics.Activity`
  there.
- Start a host with `TestHost`, never with `AlbaHost.For`: an ended host stays in memory otherwise.
- Events have the time of the injected clock, which stands still in a host test. Call `MomentPasses()` between two
  changes.
