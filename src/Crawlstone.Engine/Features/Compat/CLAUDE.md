# Traps: the Firecrawl facade under `/v2`

- Only `CompatErrors` writes an error. Its problem writer stays registered before `AddProblemDetails`, or the
  framework's own answers first.
- A job started through `/v2` sends `completed` at every end, a failed or cancelled one too. A native job sends
  `failed`, and nothing for a cancel (`JobProgress.TellsOfCancel`).
- An id in a route is `{id:guid}`. Without it `UnknownRoutes` answers 405 instead of 404.
- The SDK follows `next` only to its own scheme, host and port. Build links with `PublicAddress`.
- Put names from a request into a message, warning or path only through `SentNames`: a caller may send a header with
  its secret there. The path of a `JsonException` holds such names too.
