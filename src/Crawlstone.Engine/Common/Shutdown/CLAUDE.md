# Traps: shutdown

## Shutdown

- Services stop one after the other, so requests and messages end in `GracefulShutdown`, before all of them. Other work
  takes `ShutdownSignal`: begin nothing at `Stopping`, give up at `GraceOver`.
- `DashboardDrain` refuses `/_blazor` once the host stops. One circuit let in holds the stop up for 30 seconds.
- `JSInteropDefaultCallTimeout` stays longer than `DisconnectedCircuitRetentionPeriod`, or every closed tab logs an
  unhandled exception.
- No test in the suite sees Kestrel or the scripts. After a change there run `scripts/qa/restart.js` against a published
  copy.
