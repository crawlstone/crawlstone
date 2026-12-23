# Traps: tests

A test of one feature also meets the traps of that feature, in the `CLAUDE.md` beside its code.

- `FixtureBase` empties `Crawlstone:Proxies:TestUrl`. With a test page, a made-up proxy fails its first test and rests.
- bUnit refuses registrations after the first resolved service: register in `InitializeComponentServices` and resolve
  after it.
- A test of cost measures its own thread's work without the garbage (`ThreadWork`) in the `AloneCollection`, or memory,
  for a page and a larger one, never the clock: a busy machine fails the clock, and others' garbage fails the work.
  Whether work ends at all, `ThreadWork.Within` tells: it gives up after that much processor time.
- A scrape's time runs from before Chrome's first start. A fixture whose tests give a scrape few seconds starts it
  first, as `ActionFixture` does; better, let the time run out on a clock the test holds (`StalledReader`).
- The tests have the namespace `Crawlstone.Tests.Features.Activity`: name the span type `System.Diagnostics.Activity`
  there.
- Pages are not prerendered, so a host test sees no page content: test a page's content with bUnit.
- Start a host with `TestHost`, never with `AlbaHost.For`. The timer of ASP.NET's rate limiting holds an ended host for
  good, and nobody ends one whose start failed: hundreds of them filled the machine. `EndedHostTests` tells of one.
- A second host of a test needs the resolver, the allowed hosts and the empty proxy of `FixtureBase` too, or it asks the
  VM's proxy for the test site and gets a 502, which counts as a page.
- bUnit writes `blazor:elementReference` only into the render that made the element. On a page that renders again by
  itself, as when its list arrives, take `ReferenceId` of the component, and search and click within one `InvokeAsync`.
- Events have the time of the injected clock, which stands still in a host test: two changes at one moment have no
  order. Call `MomentPasses()` between them. A type a test appends as an event is no document any more for that host.
- A new look for a secret proves itself with `Planted`: a look that can't find a planted one proves nothing.
  `TrustedCertificate` is trusted only because a module initializer calls libc's `setenv`: OpenSSL doesn't see
  `Environment.SetEnvironmentVariable`.
