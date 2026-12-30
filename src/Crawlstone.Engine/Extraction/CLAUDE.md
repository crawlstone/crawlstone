# Traps: the formats a language model writes

- The model client's library rewrites a JSON Schema on its way out. Every client of `IChatClientFactory` goes through
  `VerbatimSchemaClient`, which sends it as written.
- A provider's exception can quote the key or the prompt. Only `ModelCalls` sees it: never log it or pass it on.
- Check a caller's schema with `JsonQueryRules`, then `SchemaValidator`, whose budget ends every check. NJsonSchema
  can't do it: it ignores `const` and can't be stopped.
- Names in a schema can hold a secret. Tell a place through `SchemaPointer.Told`.
- Whoever waits for a `ModelPlaces` holds nothing another page needs: give back the scraper's slot and the job's visit
  first (`IScrapeSteps.LeaveSiteAsync`).
- A model that isn't the server's has an `Owner`. Pass it to `ModelPlaces` and `ModelRoom`, or a slow one takes the
  places of all.
- A test scripts the model per page with `ModelFixture.ModelFor(text)`. Without `Llm` settings they answer
  `llm_unavailable`.
