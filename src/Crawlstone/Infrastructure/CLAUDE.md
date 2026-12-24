# Traps: infrastructure: host, errors, Marten, settings, audit

- `UseRouting()` stays after the error handling in `HttpRegistration`. Before it, a re-executed error page keeps the
  failed request's endpoint and answers 404.
- The backend knows no sign-in and no page. What the pipeline needs of the dashboard comes through `IHostPages`, and its
  default and fallback policy stand in a `PostConfigure`: in a `Configure` they win only when registered last.
- Outside Development the cookies are `Secure`, so a plain-http request that needs an antiforgery token fails. Behind
  Traefik, `Crawlstone:ForwardedHeaders` must name its network. `ProductionFixture` sends https.
- An event the audit log tells belongs to its feature's `IAuditSource` (`AddAuditSource<T>()`). It is built while Marten
  starts, so a source that takes `IDocumentStore` never resolves.
- Marten writes the stream's version into an aggregate's member named `Version`, and an inline projection reads it as
  0 for events of an existing stream (quick append). Count changes yourself, under another name (`SettingOverrides`).
- `Infrastructure/Urls/Suffixes/public_suffix_list.dat` is the file of publicsuffix.org, never edited: a newer one
  replaces it. `PublicSuffixes.resx` embeds it.
- A hand-written index definition stands in the words Postgres writes back, or Marten builds the index anew on every
  start: `substr(...)`, not `left(...)`. `RequestIndexesTests` checks. An index on a text without a limit loses the rows
  whose text is longer than about 2,700 bytes.
- The host stops its services one after the other, so what works for a request or a message ends in `GracefulShutdown`,
  before any of them. Work of another kind takes `ShutdownSignal`: `Stopping` begins nothing new, `GraceOver` gives up.
- The `Dockerfile` restores with `Crawlstone.csproj` alone. What the SDK adds only when it sees a source file, as it
  does `blazor.web.js` for a `.razor` file, is missing in the image and nowhere else: name it in the project file.
- The binder takes `30` for 30 days. A bootstrap setting is read and checked by hand, throws or fails its validation
  with the setting's name and what to write, and gets its row in `WrongSettingTests`.
- The settings read their secrets in `StartingAsync`, before any service starts. What has to come before that, as
  `KeyRingRotation` does, is a lifecycle service registered ahead of the features.
- A tab whose circuit ends connects again at once, and the port stays open while requests and jobs end. So
  `DashboardDrain` refuses `/_blazor` as soon as the host stops: one circuit let in holds the stop up for 30 seconds.
  No suite test sees Kestrel or the scripts: a change there runs `tools/qa/restart.js` against a published copy.
- `JSInteropDefaultCallTimeout` stays longer than `DisconnectedCircuitRetentionPeriod`. Shorter, each call to a closed
  tab ends as an unhandled exception in the log. Blazor's log of navigations is off, since it writes the whole address.
- A health check that fails is an error in the log at every probe. What is expected, such as a stop, answers by itself
  (`StoppingProbe`).
- A node of Wolverine is dead only when the lock on its file in `<temp>/crawlstone-nodes` is free (`NodeFiles`); a
  missed heartbeat or a lost connection proves nothing. Lock a file before it gets its `.node` name, never let go of the
  own lock before the process ends, and delete the own file only once the node's row is gone. Never shorten
  `StaleNodeTimeout`: a node given up alive works on.
- `DeadNodes` does nothing in Solo mode, and so in most tests. A test of a killed Crawlstone takes `CrawlstoneProcess`,
  with a `TMPDIR` of its own.
