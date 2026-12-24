State: approved 2026-12-24

## Crawlstone.Engine
Does: the whole backend is a library, `src/Crawlstone.Engine`, that any ASP.NET Core host can add and map. `src/Crawlstone`
is the one host of this repository: the Engine and the dashboard in one process, as today for whoever runs it. The tests
are split the same way, and no test project depends on another: `Crawlstone.Engine.Tests`, `Crawlstone.Ui.Tests` and
`Crawlstone.Tests` for the dashboard and the product as a whole, each with helpers of its own (decided by Maxi, 2026-12-24).
Does not:
- add a `Crawlstone.Server` project, a second image or anything for SaaS (decided by Maxi, 2026-12-24);
- put HTTP between the dashboard and the Engine (decided by Maxi, 2026-12-24);
- change a route, a setting, a contract, a table or how a page looks;
- become a NuGet package (new);
- make several instances on one database share limits, pace or live updates (new).

Done when:
1. `EngineHostTests`: a host with the Engine alone starts, answers a scrape with a key, 401 without one, and is closed on
   any other path
2. `ProjectBoundaryTests`: the Engine references neither `Crawlstone` nor `Crawlstone.Ui`, no test project references
   another, and the Engine shows its internals to `Crawlstone.Engine.Tests` alone
3. No test is red because of the split, with `openapi.v1.json` unchanged and no test lost: every test that ran before runs
   in one of the suites. Tests that were red or flaky before stay as they are (Maxi, 2026-12-24)
4. Seen in the app: sign-in, a scrape in the playground, a job's page updating live, a setting changed
5. The image builds, starts and reads a PDF

Slices: E1, E2, E3
