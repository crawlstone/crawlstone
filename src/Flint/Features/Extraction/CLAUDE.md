# Traps: the formats `json` and `summary`

- The library of the model client rewrites a JSON Schema on its way out (every property required, limits as words) and
  fails on some. `VerbatimSchemaClient` sends it as written: a new client of `IChatClientFactory` goes through it.
- A provider's exception can quote the key or the prompt. `ModelCalls` alone sees it, and turns it into words of Flint's
  own without the exception inside: never log one or hand it on.
- NJsonSchema ignores `const`, breaks on a `$ref` inside a definition and can't be stopped. A caller's schema goes
  through `JsonQueryRules` first, then `SchemaValidator`, whose budget of steps ends every check.
- A test of the formats `json` and `summary` scripts the model per page: `ModelFixture.ModelFor(text)`. Without the `Llm`
  settings a host has none, and both answer `llm_unavailable`.
