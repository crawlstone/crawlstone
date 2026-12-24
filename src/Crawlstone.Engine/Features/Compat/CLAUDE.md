# Traps: the Firecrawl facade under `/v2`

- Under `/v2` only `CompatErrors` writes an error, and its problem writer stays registered before `AddProblemDetails`:
  the framework asks the writers in order, and its own takes every request that accepts JSON.
- `src/Crawlstone.Engine.Tests/Contract` also compiles into `Crawlstone.Engine.Tests.SdkFloor` against SDK 1.0.0. An extension block
  there is `internal`, or the floor sees it twice.
- A webhook of a job started through `/v2` hears `completed` of every end, a failed or cancelled one too: Firecrawl has no other event. A native
  job's webhook hears `failed`, and nothing of a cancel (`JobProgress.TellsOfCancel`).
- An id in a `/v2` route is `{id:guid}`, or `UnknownRoutes` takes every word in its place for that route and answers 405 instead of 404.
- The SDK follows `next` until there is none, and to its own scheme, host and port alone. Build links under `/v2` with `PublicAddress`.
- A name or a word of a request goes into a message, a warning or a path only through `SentNames`: a caller may send a whole header line, secret and
  all, in its place. The path of a `JsonException` holds such names too.
