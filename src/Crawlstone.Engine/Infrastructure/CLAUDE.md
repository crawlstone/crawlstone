# Traps: host, Marten, settings, shutdown

## Host and HTTP

- `UseRouting()` stays after the error handling in `HttpRegistration`. Before it, an error page answers 404.
- The Engine knows no sign-in and no page. What the pipeline needs of the dashboard comes through `IHostPages`, and the
  host's policies through `PostConfigure`: a plain `Configure` loses to whoever registers later.
- Outside Development cookies are `Secure`, so a plain-http request with an antiforgery token fails. `ProductionFixture`
  sends https.
- The `Dockerfile` restores with the project files alone. What the SDK adds only when it sees sources, such as
  `blazor.web.js`, must be named in the project file, or it is missing in the image only.
- A failing health check logs an error at every probe. Answer an expected state yourself, as `StoppingProbe` does.

## Marten and Postgres

- Never name an aggregate's member `Version`: Marten writes the stream's version into it, and an inline projection reads
  0. Count under another name, as `SettingOverrides` does.
- Write an index definition in the words Postgres returns (`substr(...)`, not `left(...)`), or Marten rebuilds it at
  every start. An index on unlimited text fails for rows over about 2,700 bytes.
- An event for the audit log needs its feature's `IAuditSource`. A source that takes `IDocumentStore` never resolves.

## Settings and start

- Read and check a bootstrap setting by hand: the binder takes `30` for 30 days, for example. A wrong value fails with
  the setting's name and what to write, and gets a row in `WrongSettingTests`.
- Secrets of the settings are read in `StartingAsync`. What must come before that, as `KeyRingRotation` does, is a
  lifecycle service registered ahead of the features.

## Shutdown and dead instances

- Services stop one after the other, so requests and messages end in `GracefulShutdown`, before all of them. Other work
  takes `ShutdownSignal`: begin nothing at `Stopping`, give up at `GraceOver`.
- `DashboardDrain` refuses `/_blazor` once the host stops. One circuit let in holds the stop up for 30 seconds.
- `JSInteropDefaultCallTimeout` stays longer than `DisconnectedCircuitRetentionPeriod`, or every closed tab logs an
  unhandled exception.
- No test in the suite sees Kestrel or the scripts. After a change there run `tools/qa/restart.js` against a published
  copy.
- A Wolverine node is dead only when the lock on its file in `<temp>/crawlstone-nodes` is free (`NodeFiles`). A missed
  heartbeat proves nothing, so never shorten `StaleNodeTimeout`. Hold your own lock until the process ends.
- `DeadNodes` does nothing in Solo mode, so in most tests. Test a killed Crawlstone with `CrawlstoneProcess` and a
  `TMPDIR` of its own.
