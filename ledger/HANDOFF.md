# Handoff, 2026-12-23, 14:55 UTC

From the orchestrator session of 2026-12-23 (07:26 to 14:55 UTC) to a fresh one. Maxi stopped that session on purpose and asked for this file.
`ledger/RESUME.md` holds the rules and how to take over; this file only says where things stand. Delete it once it is used up.

## What Maxi asked of you

1. First give Maxi a quick overview: what is done, what is still open. The two sections below are the material.
2. Continue the build as `RESUME.md` says.

## Done

- Every feature of the brief is on `main`: scrape, search, crawl, batch and map, natively and through the Firecrawl facade `/v2`; actions, PDF and Word, JSON and summary by a model, proxies,
  webhooks, all dashboard pages, the image with compose, `docs/operations.md`, `docs/plan/HANDOVER.md`.
- Landed, reviewed and pushed: S01 to S28 (S28 without its gate), S28A to S28G, S29A, S29B, S30A, F1 to F32. No review is open.
- This session landed:
  - F30, F31, F32: a secret sent in the wrong place no longer stays in the request log. Texts kept by design stay (query, location, path patterns, selectors, D102).
  - S28F: the whole suite runs in one process again (peak 4.5 GB, 14 to 16 minutes); the known flakes are cured.
  - S28G: words and focus of the dashboard's dialogs, letters typed right after opening Settings; UX passed at the second look.
  - S28: stock of the security tests and of all rulings.
- Last whole suite: 7498 tests, 0 failed, 21 skipped (live tests behind `FLINT_LIVE=1`), in S28's worktree before S28G came in. S28G had its own green run before its rebase. Together the two have
  been built, but **the whole suite has not run on today's `main`**.

## Open, in this order

| # | What | State | Where |
|---|---|---|---|
| 1 | **F33:** pages that refresh themselves at once (RS28-1 to 5), the last narrow security proofs (RS28-6 to 8). Two medium findings, among them a waiting page taken as finished and cached | not begun | `decisions.md`, "Review of S28" |
| 2 | **F34:** focus on a slow line, five low findings (RS28G-1 to 5) | not begun, may run beside F33 | `decisions.md`, "Code review of S28G" |
| 3 | A code review of each, a UX look at F34 before it lands | | `RESUME.md`, "After a hand-back" |
| 4 | **The gate of S28:** three whole suites in a row, green, on `main`; the orchestrator runs it | due after F33 and F34 | `decisions.md`, "What S28 takes", item 6 |
| 5 | **S29:** live smoke on real sites, fixes what it finds; Chrome's memory in the built image; the suite with the network cut | waits for the gate | `grep -n '→ S29' ledger/decisions.md` |
| 6 | **S30:** the plan texts and the handover brought up to date, the evidence of `00-cto-plan.md` §13 | waits for S29 | `grep -n '→ S30' ledger/decisions.md` |
| 7 | 61 owner calls, each with its default; none blocks the build | Maxi's | `ledger/owner-calls.md` |

F33 and F34 were launched once and stopped by the usage limit before they wrote anything: their worktrees and branches are gone, start them fresh.

## Good to know

- `STATE` is `continue` and `LOCK` is `free`, so the hourly watchdog may start a session of its own. `ledger/tools/lock.sh take` decides who works; "held" means it was first.
- The account's weekly usage limit stopped both workers at about 14:47 UTC, with a reset on 2026-12-29, 21:00 UTC. Maxi has since made some usage available. A worker that fails with "weekly limit" (429):
  update the ledger, free the lock, end.
- In the VM of this session Docker's Postgres and SearXNG are stopped; `scripts/dev-services.sh` starts them.
