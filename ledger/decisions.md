# Decisions

Newest section last. Plan decisions P1 to P20 are in `docs/plan/00-cto-plan.md` §10. Rulings on reviews get a section
per slice, precise enough for a builder that never saw the review: accepted with fix, test and the slice that takes
it, or rejected with the reason.

## Setup (2026-12-21)

- **D1. Agent names carry the prefix `flint-`** (files `builder.md`, `reviewer.md`, `ux-reviewer.md`, `sweeper.md`).
  Sessions hold several repositories side by side, and Typeshift and Outreach define a `builder`, `reviewer` and
  `ux-reviewer` of their own.
- **D2. The ledger is committed** and visible on GitHub, as the owner asked. Builders commit their report with their
  slice.
- **D3. SDK releases in the contract tests: 1.0.0 and the latest.** The release Outreach uses stands only in its old
  repository, which is off limits. Owner call 6.
- **D4. Compat covers v2 only,** since no `firecrawl-sdk` release calls v1 (run against a local listener,
  research/firecrawl.md).
- **D5. Alba stays at 8.5** as bootstrap pinned it and the brief names it.
- **D6. robots.txt that answers 5xx or cannot be read blocks the fetch,** as RFC 9309 demands. The toggle is the way
  out.
- **D7. The map feature gets a folder of its own,** `Features/Mapping`, so it can be built beside jobs. The plan's §3
  lists it under Jobs. `UrlNormalizer` sits in Infrastructure, which both use.
- **D8. The required group stays `flint-admins`,** bootstrap's default.
- **D9. The dashboard has no own sign-in page.** A page request goes straight to Authentik; the access documents get
  the UX QA.

## S01 hand-back (2026-12-21)

- **D10. The contracts S01 chose stand,** where they differ from the plan: `FlintError.RetryAfter` and
  `.NotConfigured`; browser, request and action records in Fetching, content options in Content; `/v2`, `/files` and
  `/openapi` are API paths. `ledger/reports/S01.md` lists them.
- **D11. S06 maps OpenAPI** (`AddOpenApi`, `MapOpenApi`), S28 writes the layering convention test of 00 §3.
- **D12. A file token is a capability,** so it must not reach logs or telemetry: S06 redacts `/files/{token}` and never
  stores it in the request log; S27 checks the exported spans.
- **D13. `/files` holds a database connection while a slow client reads.** S27 bounds it: read the blob in chunks with
  a connection per chunk, or a deadline on the response.
- **D14. No axe package** (MPL-2.0 for its script). The UX reviewer checks contrast, names and focus by hand.
- **D15. Commit trailers:** a worker uses the attribution its own session's reminder prescribes, not the
  orchestrator's.
