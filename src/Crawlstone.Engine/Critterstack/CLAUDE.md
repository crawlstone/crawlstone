# Traps: Marten, Postgres, dead instances

## Marten and Postgres

- Never name an aggregate's member `Version`: Marten writes the stream's version into it, and an inline projection reads
  0. Count under another name, as `SettingOverrides` does.
- Write an index definition in the words Postgres returns (`substr(...)`, not `left(...)`), or Marten rebuilds it at
  every start. An index on unlimited text fails for rows over about 2,700 bytes.
- An event for the audit log needs its feature's `IAuditSource`. A source that takes `IDocumentStore` never resolves.

## Dead instances

- A Wolverine node is dead only when the lock on its file in `<temp>/crawlstone-nodes` is free (`NodeFiles`). A missed
  heartbeat proves nothing, so never shorten `StaleNodeTimeout`. Hold your own lock until the process ends.
- `DeadNodes` does nothing in Solo mode, so in most tests. Test a killed Crawlstone with `CrawlstoneProcess` and a
  `TMPDIR` of its own.
