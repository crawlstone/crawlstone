# Traps: the formats `json` and `summary`

- The library of the model client rewrites a JSON Schema on its way out (every property required, limits as words) and
  fails on some. `VerbatimSchemaClient` sends it as written: a new client of `IChatClientFactory` goes through it.
- A provider's exception can quote the key or the prompt. `ModelCalls` alone sees it, and turns it into words of
  Crawlstone's own without the exception inside: never log one or hand it on.
- No package checks a schema here: NJsonSchema ignores `const`, breaks on a `$ref` inside a definition and can't be
  stopped. A caller's schema goes through `JsonQueryRules` first, then `SchemaValidator`, whose budget of steps ends every check.
- The names in a schema are the caller's, and one can be a whole header line: a message tells a place of it through
  `SchemaPointer.Told`, and `LoggedOptions` keeps no schema that is refused.
- A test of the formats `json` and `summary` scripts the model per page: `ModelFixture.ModelFor(text)`. Without the
  `Llm` settings a host has none, and both answer `llm_unavailable`.
- A model reads a page only with one of the `ModelPlaces`, and whoever waits for one holds nothing another page needs: the
  scraper gives back its slot, a job its visit (`IScrapeSteps.LeaveSiteAsync`). Whoever has a place waits for the model alone.
