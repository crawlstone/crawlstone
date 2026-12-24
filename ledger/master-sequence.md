# Master sequence

One row per slice, in priority order: a slice may start when every slice it depends on has landed and nobody running
owns one of its paths. `F:X` is `src/Crawlstone/Features/X/` and `src/Crawlstone.Tests/Features/X/`. A slice may always
write its own `ledger/reports/<slice>.md` and `ledger/progress/<slice>.md`.

**Granted files.** Beyond its paths a slice may add lines, never restructure, in: `src/Crawlstone/appsettings.json`,
`.env.example`, `src/Crawlstone/Components/Ui/Foundations/icons.txt` with its generated `IconGlyphs.cs` and `IconName.cs`,
the `CLAUDE.md` files (traps, each beside its feature). A slice with a page takes its `@page` line out of `src/Crawlstone/Components/Shell/PlaceholderPage.razor`.
S04 and S08 may add middleware lines in `src/Crawlstone/Infrastructure/Http/HttpRegistration.cs`. Packages go through S01. A later need is named in the brief by the orchestrator, for one running
slice at a time.

**Tier and effort** follow the kind (`RESUME.md`, Launching): mechanical = mid, low; feature = mid, medium, reviewer
mid, medium; risky = strong, high, reviewer mid, high.

| Slice | Goal | Plan | Owns | Depends on | Kind | Status |
|---|---|---|---|---|---|---|
| S01 | Shared contracts: packages, an empty registration and page stub per feature, `CrawlstoneError` with catalog and problem details, `Caller`, `UrlNormalizer`, `IBlobStore` with `/files`, `ILiveFeed` | 10 §1, §3; 40 §5; 60 §3; 80 §4 | `src/`, `Directory.Packages.props`; runs alone | — | feature | landed e8d9b8f.., 697 tests, reviewed |
| S02 | Settings overlay, change and reset, secrets, catalog; audit entries | 80 §3; 00 §4, §8 | F:Settings, F:Audit, F:ApiKeys, `src/Crawlstone/Infrastructure/Settings/` + tests | S01 | risky | landed 0e11f3d..d0a4785, 803 tests, reviewed |
| F1 | Fixes R1-3 to R1-6, D19, D22, D23, R2-1 to R2-6, review of S04 | `decisions.md` | F:Settings, F:Audit, F:ApiKeys, `src/Crawlstone/Infrastructure/{Live,Urls,Errors,Blobs,Settings,Authentication}/` + tests, `CLAUDE.md` | S02, before S06 | feature | landed 563e59c..8bf9705, 1786 tests, reviewed |
| S03 | Test site; address guard, HTTP rung, page judge, host gate, robots | 20 §1, §3–§6, §9; 70 §3, §6 | F:Fetching, `src/Crawlstone.Tests/Testing/` | S01 | risky | landed 2e4fe50..9fd532f, 1530 tests, reviewed |
| S04 | API keys, key scheme, rate limits, `/me` | 10 §4; 00 §7 | F:ApiKeys, `src/Crawlstone/Infrastructure/Authentication/`, `Infrastructure/Authorization/` + tests | S02 | risky | landed d2cdc7d..8f0e6ff, 932 tests, reviewed |
| S05 | Content from HTML: decode, clean, main content, markdown, metadata, links, corpus | 30 §1–§6, §10 | F:Content, `src/Crawlstone.Tests/Testing/Corpus/` | S01 | feature | landed b8b56a0..0a66184, 1757 tests, reviewed |
| F2 | Fixes R5-1 to R5-13: hostile pages; RF1-1 to RF1-3 | `decisions.md` | F:Content, F:Settings, `src/Crawlstone.Tests/Features/ApiKeys/`, `src/Crawlstone/Features/FeatureRegistration.cs` | S05 | escalated defect | landed 9a67636..c0fe292, 2622 tests, reviewed |
| S06 | Scrape pipeline on the HTTP rung, page cache, native endpoint, request log | 10 §2.1, §2.2; 40 §7; 00 §3 | F:Scraping, F:Activity, OpenAPI mapping in `src/Crawlstone/Infrastructure/Http/` | S03, S04, S05, F1 | risky | landed ace29f4..e978d20, 2007 tests, reviewed |
| S07 | Egress gateway, browser pool, browser rung, ladder, screenshots | 20 §2, §4.3, §7 | F:Fetching | S03 | risky | landed 59e7f8a..9f4406e, 2322 tests, reviewed |
| S08 | Compat facade: reader, errors, scrape, account routes; contract tests on both SDK releases | 10 §5; 70 §5 | F:Compat, `src/Crawlstone.Tests/Contract/`, `src/Crawlstone.Tests.SdkFloor/`, `Crawlstone.slnx`, `src/Crawlstone/Infrastructure/{Errors,Http}/` + tests; for R6 F:Scraping, F:Activity | S06 | risky | landed 81773cb..3bf52b9, 2572 tests, reviewed |
| S09 | Design system completed, shell, palette, shortcuts, gallery | 60 §2, §3 | `src/Crawlstone/Components/`, `src/Crawlstone/wwwroot/`, `src/Crawlstone.Tests/Components/`, `docs/qa/S09/` | S01 | feature, UI | landed 32054ee..c8e2552, 3216 tests, UX passed by D57, reviewed |
| F4 | Fixes R9-1 to R9-7: pointer events, chosen items, JS modules | `decisions.md` | `src/Crawlstone/Components/`, `src/Crawlstone/wwwroot/`, tests of them, `tools/qa/` | S09 | feature | landed 8137520..bc99cee, 3516 tests, reviewed |
| S10 | Proxy pool, selector, health, import, proxy rungs | 20 §8 | F:Proxies, F:Fetching | S02, S07 | risky | landed 2c48a06..6c8a34d, 2778 tests, reviewed |
| F3 | Fixes R10-1 to R10-10: a site can rest a proxy, import, health | `decisions.md` | F:Proxies, F:Fetching | S10 | escalated defect | landed a94b80b..e382fd2, 3480 tests, reviewed |
| F5 | Fixes RF3-1 to RF3-3, RF3-5, RF3-6: overlapping proxy tests, import, credentials | `decisions.md` | F:Proxies, `src/Crawlstone/Features/Fetching/Http/`, `src/Crawlstone.Tests/Features/Fetching/Http/` | F3 | escalated defect | landed cb9dd1f..d33d211, 3671 tests, 1 red (RF4-7, not its own), reviewed |
| F6 | RF3-5, RF5-1: a site never gets a proxy password it can trigger; D79: uses of a key counted twice | `decisions.md` | `src/Crawlstone/Features/Fetching/Http/`, `src/Crawlstone.Tests/Features/Fetching/Http/`, F:ApiKeys without `Pages/` | F5 | escalated defect | landed 0ebc862..c375ac0, 3694 tests, 1 red (RF4-7, not its own), reviewed |
| F7 | Fixes RF6-1 to RF6-3: a silent probe is no "no", a dead proxy without a verdict | `decisions.md` | `src/Crawlstone/Features/Fetching/Http/`, `src/Crawlstone.Tests/Features/Fetching/`, F:Proxies | F6 | escalated defect | landed 5bb76e5..fd664ab, 3874 tests, 1 red (RF4-7, not its own), reviewed |
| F9 | Fixes RF7-1, 2, 4, 5; RF3-4, RF3-7; RF5-2 to RF5-4 | `decisions.md` | `src/Crawlstone/Features/Fetching/{Http,Robots,Judging}/` + tests, F:Proxies | F7 | risky | landed 5eb19be..9e4b0bb, 4072 tests, reviewed |
| S11 | Actions through both facades | 10 §2.3; 20 §7 | F:Fetching without `Http/`, `Robots/`, `Judging/` while F9 runs, F:Compat, F:Scraping | S08, F7 | feature | landed 3f1667d..de65031, 4012 tests, reviewed |
| F11 | Fixes D93, RS11-1 to RS11-9: actions run once, hostile scripts, large PDFs, search | `decisions.md` | F:Fetching without `Http/`, `Robots/`, `Judging/` (F9 had them), F:Scraping, F:Compat, F:Searching, `src/Crawlstone.Tests/Contract/` | S11, before S13, S15, S24 | escalated defect | landed 536cd2e..c9d4c04, 4201 tests, reviewed |
| F12 | Fixes RF11-1 to RF11-3: a script that never ran, a half character, tunnels of ordinary pages | `decisions.md` | `src/Crawlstone/Features/Fetching/Browsing/` + tests | F11 | escalated defect | landed bf317d9..2234a40, 4333 tests, 1 red (D107, not its own), reviewed |
| S12 | PDF and DOCX | 30 §7 | F:Content | F2 | risky, for the fixes of RF2 | landed 587b66c..b29803f, 3300 tests, reviewed |
| S13 | JSON and summary by LLM | 30 §8 | F:Extraction, F:Scraping (after F13). R12 went to S28B | S06, S02 | feature | landed by its lead, reviewed (`reports/S13.md`) |
| S14 | Search: providers, native endpoint, scraping of hits | 50 | F:Searching, `deploy/searxng/` | S06, S02 | feature | landed 908b3bc..248a1b4, 3391 tests, reviewed |
| S15 | Compat search | 50 §6; 10 §5 | F:Compat, `src/Crawlstone.Tests/Contract/`; for R14 F:Searching; for D47 `src/Crawlstone/Infrastructure/Http/` | S14, S08 | feature | landed 2f7f770..6f70bf1, 4376 tests, reviewed |
| S16 | Job engine and batch, native | 40 §1–§3 | F:Jobs; for D65 one line in `src/Crawlstone/Features/Scraping/Scraper.cs` | S06 | risky | landed db8e138..47c4a71, 3584 tests before the rebase, reviewed |
| S17 | Crawl | 40 §4 | F:Jobs | S16 | risky | landed 5bc8412..e69ee5b, 3829 tests, reviewed |
| F8 | Fixes RS17-1 to RS17-8: slow hosts with redirects, hostile sitemaps, killer pages | `decisions.md` | F:Jobs | S17 | escalated defect | landed a4d5af5..9fb1b9e, 3959 tests, 1 red (D92, not its own), reviewed |
| S18 | Map and sitemaps | 40 §6 | F:Mapping; for D86 the moves out of F:Jobs, after F13 | S06 | feature | landed by its lead, reviewed (`reports/S18.md`) |
| S19 | Webhooks | 40 §8 | F:Jobs; for RS21-5 F:Activity | F8 | risky | landed 4b7b19b..050c906, 4304 tests, reviewed |
| F13 | D107 first, then fixes RS19-1 to RS19-8: a crawl's actions stay on the named site, webhook leftovers | `decisions.md` | F:Jobs, `src/Crawlstone/Features/Fetching/{Browsing,Ladder}/` + tests, F:Scraping | S19, F12, before S18, S20, S25 | escalated defect | landed 77719f5..2ca2706, 5120 tests before the last rebase, reviewed |
| F14 | L1, L3 and the judge's part of L2 of the live look, and the net for all three: a success without text is never cached and carries a warning | `reports/S29A-1.md`, `reports/S29A-2.md`; `decisions.md`; 20 §3, §7, §10 | `src/Crawlstone/Features/Fetching/Judging/` + tests (after S26), `src/Crawlstone/Features/Fetching/{Browsing,Ladder}/` + tests, F:Scraping (both after F13, and beside S13's wiring) | S29A-1 | escalated defect | landed by its lead, reviewed (`reports/F14.md`) |
| F15 | L4, L5, L9, L15, L16, L19, L21 of the live look: pictures, walls, consent (D119); SA-1, D102 | `reports/S29A.md`; `decisions.md`; 20 §2, §7 | F:Fetching | F14; F18 for `Browsing/ActionRunner*`, scripts and tabs | risky | landed by its lead, reviewed (`reports/F15.md`) |
| F16 | L6 to L8, L13, L14, L17, L18, L20 of the live look: search hits, native 400, request log (D120) | `reports/S29A.md`; `decisions.md` | F:Searching, `src/Crawlstone/Infrastructure/Http/` + tests, F:Activity; for UX22-7, 8 and RS22-7 (after F17) `Features/ApiKeys/Pages/` + tests | S20, S22 | feature | landed by its lead, reviewed (`reports/F16.md`) |
| F17 | Fixes RS22-1 to RS22-6: a new API key is never lost before it was seen | `decisions.md`; 60 §4.5 | `Features/ApiKeys/Pages/` + tests, `docs/qa/S22/` | S22 | escalated defect | landed by its lead, reviewed (`reports/F17.md`) |
| F18 | Fixes RS13-1 to RS13-3: a login types its password into the named site alone | `decisions.md`; 20 §7; 40 §4 | `src/Crawlstone/Features/Fetching/Browsing/` + tests | F13 | escalated defect | landed by its lead, reviewed (`reports/F18.md`) |
| F19 | Fixes RS23-1, RS23-2, RS23-5: nobody kills a secret somebody else just rotated | `decisions.md`; 60 §4.7, §5 | F:Settings | S23 | escalated defect | landed by its lead, reviewed (`reports/F19.md`) |
| F20 | Fixes RS26-1 to RS26-6, RS23-3, RS23-4 | `decisions.md`; 60 §4.6, §4.8 | F:Proxies (after S28C's last part), F:Audit, `tools/qa/` | S23, S26 | feature | landed by its lead, reviewed (`reports/F20.md`) |
| F21 | M1, M2, M3 of the second live look: a page's own text goes missing | `reports/S29B-1.md`; 30 | F:Content, `src/Crawlstone.Tests/Testing/Corpus/` | S28B | escalated defect | landed by its lead, reviewed (`reports/F21.md`) |
| F22 | M4, M5 and M6 of the second live look: a firewall is not robots.txt, half a page is not the whole, "Loading..." beside a menu counts as the content | `reports/S29B-1.md`, `reports/S29B.md`; 20 §3, §7 | `src/Crawlstone/Features/Fetching/{Judging,Ladder,Robots}/`, `Browsing/PageVisit.cs`, `Browsing/PageReadiness*` + tests | F14 | escalated defect | landed by its lead, reviewed (`reports/F22.md`) |
| F23 | OP-1 to OP-11 of the second live look: settings that mislead an operator | `reports/S29B-3.md`; 80 §3.2 | `src/Crawlstone/Infrastructure/{DataProtection,Hosting,Authentication,Http}/` + tests, `.env.example`, `docker-compose.yml`, `docs/operations.md`; `Dockerfile` and `Crawlstone.csproj` after S30A-2 | S29B | feature | landed by its lead, reviewed (`reports/F23.md`) |
| F24 | U2, U12, U14 of the second live look: one open tab makes every stop an outage of 30 s | `reports/S29B.md`; 80 §6 | `src/Crawlstone/Infrastructure/{Hosting,Http,Rendering}/` + tests; beside F23, which has the bootstrap settings there | S27B | feature | landed by its lead, reviewed (`reports/F24.md`) |
| F25 | U1, U5, U6 of the second live look: a reset signing secret stops all webhooks unseen; two saves at once | `reports/S29B.md`; 60 §4.7 | F:Settings; for U1 the words and the check in F:Jobs `Webhooks/` | F19 | feature | landed by its lead, reviewed (`reports/F25.md`) |
| F26 | U4, U7 to U11, U13 of the second live look: rows, words and counts of the pages | `reports/S29B.md`; 60 | F:Activity, F:Audit `Pages/`, F:ApiKeys `Pages/`, F:Jobs `Pages/`; `Components/` through S28D, which has U3 | S28D's first part | feature, UI | landed by its lead, reviewed (`reports/F26.md`) |
| F27 | The job pages show a job's warnings (`JobSummary.Warnings`, D124) | `reports/S28E-2.md`; 60 §4.3 | F:Jobs `Pages/` + tests | S28E-2, F26 | feature, UI | landed by its lead, reviewed (`reports/F27.md`) |
| F28 | A page with actions hangs to its timeout in one of ten runs; a page whose script leaves for a silent address does so always | `decisions.md`; `reports/F18.md`, `reports/F15.md`; 20 §7 | `src/Crawlstone/Features/Fetching/Browsing/` + tests, `src/Crawlstone/Features/Fetching/CLAUDE.md`, `src/Crawlstone.Tests/Testing/Site/` | F15, F18 | escalated defect | landed bf303cdc..c154bc63, 6963 tests, 1 red (path-seeded, not its own), reviewed |
| F29 | RF28-1 to RF28-7; tests that depend on the folder they are built in; a header that isn't ASCII | `decisions.md`; 20 §7, §10 | F:Fetching, `src/Crawlstone.Tests/Testing/`, `src/Crawlstone.Tests/Features/Scraping/`; for the header the request rules of F:Scraping and F:Compat + tests | F28 | risky | landed 01834810..325f2afc, 7222 tests, reviewed |
| F30 | RF29-1 to RF29-7: a secret in a header's name stays in the request log; a page given up too early behind a second action | `decisions.md`; 20 §7, §10 | F:Fetching, F:Scraping, `src/Crawlstone/Features/Searching/Searcher.cs` + tests | F29, before S28 | escalated defect | landed 26d13d2c..9c064661, 7270 tests, reviewed |
| F31 | F30-A to F30-C: what a caller sent under a wrong name stays in the request log, by `/v2` and search | `decisions.md`, "F30 landed"; `reports/F30.md` | F:Compat, F:Searching, `src/Crawlstone.Tests/Contract/` | F30, before S28 | escalated defect | landed d0bf8e32..12cf4667, 7336 tests, 1 red (F31-D, not its own), reviewed |
| S20 | Compat jobs and map | 10 §5; 40 §8 | F:Compat, `src/Crawlstone.Tests/Contract/`; for RS15 F:Searching, `src/Crawlstone/Infrastructure/Http/` + tests | S15, S18, S19 | risky | landed by its lead, reviewed (`reports/S20.md`) |
| S21 | Demo data; request log page; activity page | 60 §3, §4.1, §4.4 | F:Activity, `src/Crawlstone/Infrastructure/DemoData/`, `docs/qa/S21/`; for RF4 `src/Crawlstone/Components/Ui/`, `src/Crawlstone/wwwroot/js/`, `src/Crawlstone.Tests/Components/Ui/` | S06, F4 | feature, UI | landed c8bd02f..836cc11, 3924 tests, UX passed (UX21-1 to 9 closed), reviewed |
| F10 | Fixes RS21-1 to 4, 6 to 8: live updates of the request log, its queries and tests | `decisions.md` | F:Activity, `src/Crawlstone/Components/Ui/` + tests | S21, before S22 and S23 | escalated defect | landed 696f4b6..b75b242, 4061 tests, reviewed |
| S22 | API keys page | 60 §4.5 | `Features/ApiKeys/Pages/` + tests, `docs/qa/S22/`; for RF10 `src/Crawlstone/Infrastructure/Live/`, `src/Crawlstone/Components/Ui/DataDisplay/` + tests, F:Activity | S04, S09, S21 | feature, UI | landed de3a6a4..fbd1045, 4441 tests before the rebase, UX passed, reviewed |
| S23 | Settings and audit pages | 60 §4.7, §4.8 | F:Settings, F:Audit, `docs/qa/S23/` | S02, S09, S21 | feature, UI | landed ce2589e..d43df89, 5540 tests, UX closed, reviewed |
| S24 | Playground | 60 §4.2 | F:Playground, `docs/qa/S24/`; for D112 F:Searching, F:Extraction, F:Settings | S11, S13, S14, F4 | feature, UI | landed by its lead, reviewed (`reports/S24.md`) |
| S25 | Jobs pages | 60 §4.3 | `Features/Jobs/Pages/` + tests, `docs/qa/S25/`; for RF10-2 `src/Crawlstone/Infrastructure/Live/`, `src/Crawlstone/Components/Ui/DataDisplay/`, for D113 `src/Crawlstone/Components/Shell/` + tests | S19, S21 | feature, UI | landed by its lead, reviewed (`reports/S25.md`) |
| S26 | Proxies page | 60 §4.6 | F:Proxies, `docs/qa/S26/`; for RF9 `src/Crawlstone/Features/Fetching/{Http,Robots,Judging}/` + tests | F9, S21 | feature, UI | landed 2b9b0fd..fb36b99, 5323 tests before the last rebase, UX closed, reviewed |
| S27A | The image, compose, Chrome's sandbox probe, `docs/operations.md` | 80 §1, §2, §7, §8 | `Dockerfile`, `.dockerignore`, `docker-compose.yml`, `deploy/`, `scripts/`, `docs/operations.md`, the launch of Chrome in `src/Crawlstone/Features/Fetching/Browsing/` + tests (after F13), `src/Crawlstone/Features/Fetching/BrowserOptions.cs`, `src/Crawlstone/Crawlstone.csproj` | S07 | feature | landed by its lead, reviewed (`reports/S27A.md`) |
| S27B | Retention sweep, telemetry, health, shutdown | 80 §4, §5, §6, §7 | `src/Crawlstone/Infrastructure/{Blobs,Telemetry,Health,Hosting,Messaging}/`, a new `Infrastructure/Retention/`, tests of them; added lines for spans and metrics in any feature, last | S16 | feature | landed by its lead, reviewed (`reports/S27B.md`) |
| S28A | Security tests and conventions: every row of 70 §6 and §7, and fixes of what they find | 70 §6, §7, §10 | new `src/Crawlstone.Tests/Security/`, `src/Crawlstone.Tests/Conventions/`; small fixes in any feature no slice is changing, last | S11, S19 | risky | landed by its lead, reviewed (`reports/S28A.md`) |
| S28B | Content: R12, hostile documents, real pages read next to their markdown (D31, D32, D68, D74) | 30; `decisions.md` | F:Content, `src/Crawlstone.Tests/Testing/Corpus/` | S12 | risky | landed by its lead, reviewed (`reports/S28B.md`) |
| S28C | Stored data and tests that depend on load: D20, D72, D77, D90, D95, D108 without `LargePageTests` | 70 §8, §9; `decisions.md` | `src/Crawlstone/Infrastructure/Persistence/`, F:ApiKeys without `Pages/`, `src/Crawlstone.Tests/Testing/`, the tests those decisions name; F:Proxies after S26, F:Jobs after F13 | S16 | risky | landed by its lead, reviewed (`reports/S28C.md`) |
| S28D | The components carry what three pages broke on: D125, D126, D116 and the small UI rulings for S28 | `decisions.md`; 60 §2, §5 | `src/Crawlstone/Components/`, `tools/qa/`, `docs/qa/S28D/`; `Pages/` of ApiKeys, Settings, Jobs, Activity, Playground; of Proxies and Audit after F20 | S25, S26, F19 | risky, UI | landed by its lead, reviewed (`reports/S28D.md`) |
| S28E | Backend rulings for S28: D60, D111, D124, L12, RS20-6, the model outside a job's worker (`reports/S13.md`), what is left of L18 (`reports/F16.md`), flakes of the reports | `decisions.md`; 40; 50 | F:Jobs, F:Extraction, F:Searching, F:Compat, `src/Crawlstone/Infrastructure/{Messaging,Json}/`; F:Scraping and F:Fetching for L18 after F15; F:Proxies tests after F20 | S13, S20, F16 | risky | landed by its lead, reviewed (`reports/S28E.md`) |
| S28F | SM-1 to SM-3: the whole suite in one process; the flakes, RF30-1 to 3, the twin of `PostgresTime` (items 1, 4, 5, 7) | `decisions.md`, "What S28 takes", "The suite's memory"; `reports/S28-memory.md`; 70 §8 | `src/Crawlstone.Tests/` without F:Compat, F:Searching, `Contract/`; `src/Crawlstone/Features/Fetching/`, `src/Crawlstone/Features/Audit/`, `src/Crawlstone/Infrastructure/Persistence/` | F30 | risky | landed 92e5397f..1075ec50, 7371 tests, reviewed |
| S28G | Items 2 and 3: the second look at `/settings` and `/api-keys?action=issue`, words and focus of the settings and webhook dialogs | `decisions.md`, "What S28 takes"; 60 | F:Settings, F:ApiKeys `Pages/`, F:Jobs `Pages/`, `src/Crawlstone/Components/`, `docs/qa/S28G/` | S28D | feature, UI | landed 29f1b56a..f6ef7615, 7471 tests before the rebase, UX passed, reviewed |
| F32 | RS28F-1 to RS28F-6; F31-A to F31-C; the six real seconds of `ErrorContractTests` (items 8, 9) | `decisions.md`, "Review of S28F", "F31 landed"; 20 §7 | F:Fetching, F:Extraction, F:Scraping, `src/Crawlstone/Infrastructure/Http/` + tests, `src/Crawlstone.Tests/{Contract,Testing}/` | S28F | risky | landed 4ffa3e5c..9c9be14c, 7472 tests, reviewed |
| F33 | RS28-1 to RS28-8: pages that refresh themselves at once, the last narrow security proofs | `decisions.md`, "Review of S28"; 20 §7; 70 §6 | F:Fetching, `src/Crawlstone.Tests/Security/`, `src/Crawlstone.Tests/Testing/` | S28, before its gate | escalated defect | landed 96534b29..ced2c014, 2448 tests of its areas, reviewed |
| F34 | RS28G-1 to RS28G-5: focus on a slow line | `decisions.md`, "Code review of S28G"; 60 §5 | F:Settings, F:ApiKeys `Pages/`, `src/Crawlstone/Components/`, `src/Crawlstone/wwwroot/`, `docs/qa/F34/`; one convention in `src/Crawlstone.Tests/Conventions/` | S28G, before the gate | feature, UI | landed ffefa6fd..b2753713, UX closed, reviewed |
| S28 | The end of hardening: every finding and ruling of the ledger is closed or has its reason, two green suites (D138) | 70 §6–§10; 00 §13 | `src/`; runs alone | S28C–S28E, S29B, F15, F18, F20–F34, S28F, S28G | risky | landed 0d8eda22..d504fb79, 7498 tests, reviewed; the gate passed: twice 7605 tests, 0 failed |
| S29A | First live look: the engine, search, crawl, batch and both facades against real sites. Finds, doesn't fix | 00 §13 | `src/Crawlstone.Tests/Live/`, `docs/qa/live/`; no product code | S15, S17 | feature | landed 1876e09..6c6a8ba, 4396 tests, no product code |
| S29B | Second live look: all that came after S29A, the built stack from a clean checkout, and Outreach's way of using it. Finds, doesn't fix | 00 §13 | `src/Crawlstone.Tests/Live/`, `docs/qa/live/`; no product code | S20, S25, S27A | feature | landed, no product code (`reports/S29B.md`) |
| S29 | Live smoke: public sites, SearXNG, both facades, every page; fixes what it finds | 00 §13 | any path; runs alone | S28 | feature | landed 45108da3..dd2314eb, no product code; 21 live tests green, 19 of 20 new sites (`reports/S29.md`) |
| S30A | Handover, written against main as it is: `docs/plan/HANDOVER.md`, README, order in `docs/` and `CLAUDE.md`, D85, RF11-4 | 00 §13; 80 §8; brief | `docs/` without `docs/qa/` and `docs/operations.md`, `README.md`, `CLAUDE.md` | S27A, S27B | feature | landed by its lead, reviewed (`reports/S30A.md`) |
| S30 | The handover brought up to the last state, with the evidence of 00 §13 | 00 §13; brief | `docs/`, `README.md`, `CLAUDE.md` | S30A | mechanical | landed 07fbcd57..273b9456, docs only; the last rows of HANDOVER §13 filled after the gate |
| E1 | Untangle the backend from the dashboard, inside `src/Crawlstone`; `EngineHostTests` | 90 §1, §2; `cards.md` | `src/`; runs alone | S30 | risky | landed 2f0c0c97..4345380e, 7610 tests, 3 red (2 known, `ActionsRunOnceTests` flaky before E1 too), reviewed |
| E2 | Move the backend to `src/Crawlstone.Engine` | 90 §1, §3; `cards.md` | the whole repository without `ledger/` and `docs/plan/`; runs alone | E1 | mechanical | landed ad000a38..980e0a00, 7610 tests, 4 red (3 known, `ERR_NETWORK_CHANGED` once), reviewed |
| E3 | Split the tests; `ProjectBoundaryTests`; app and image check | 90 §4; `cards.md` | the whole repository without `ledger/` and `docs/plan/`; runs alone | E2 | feature | landed 882c8006..64eb654a, 7616 tests, 3 red (all known before), reviewed |
| E3F | RE3-1 to RE3-3: three tests ask again what they asked before the split | `decisions.md` | `src/Crawlstone.Tests/`, `src/Crawlstone.Engine.Tests/Features/ApiKeys/` | E3 | feature | landed d958774a..a846c7d8, `Crawlstone.Tests` 1107 passed; tests only, no review of its own |

## Waves (a proposal; the rule above decides)

1. S01
2. S02 + S03
3. S04 + S05
4. S06 + S07 (S07 may start as soon as S03 has landed)
5. S08 + S09
6. S10 + S14
7. S12 + S16
8. S11 + S17
9. S13 + S15
10. S18 + S19
11. S20 + S21
12. S22 + S24
13. S23 + S25
14. S26 + S27
15. S28
16. S29
17. S30

UI slices close with a `crawlstone-ux-reviewer` in the slice's worktree **before** landing, then a code reviewer after
it.
