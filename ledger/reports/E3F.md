# E3F: three test fixes from the review of E3

## Commits
- d958774a Moved the fake admin test of ApiKeys back to the product's tests
- 58bbb121 Added EndpointPolicyTests.cs to the product, over the routes of the host
- 0473bb85 Fixed RunWithModelTests.cs, the model answers only the page's text

## Tests

- `Crawlstone.Tests` whole: 1107 passed, 0 failed (under the suite lock). Conventions: 256 passed.
- `Crawlstone.Engine.Tests`, `Features.ApiKeys` only: 124 passed.
- Build: 0 warnings, 0 errors. `dotnet format --verify-no-changes`: clean.

## Seen red (mutation uncommitted, then undone)

- RE3-1: `Policies.Api` built without the ApiKey scheme, so the Development scheme passes it: 500 instead of 401.
- RE3-2: the page's `<p>{Playground.Text}</p>` replaced by `<p>Other</p>`: failed.
- RE3-3: `app.MapGet("/api/dashboard-probe", ...)` in `MapDashboard`, no policy: failed.

## Deviations

- The product's `EndpointPolicyTests` reads `/api`, `/v2`, `/files` and `/openapi` (the Engine's copy reads
  `/api/v1` and `/v2`), so a host route outside `/api/v1` fails too.
- It skips `/api/test`, `/v2/test` (the tests' own routes) and the Engine's `/api/{**path}`, which takes only unknown
  addresses and names no policy.

## Not checked

- No app check: tests only, nothing visible changed.
- Engine suite beyond `Features.ApiKeys`.
