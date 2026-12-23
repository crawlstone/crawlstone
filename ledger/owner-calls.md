# Owner calls

What only Maxi can do or decide. Nothing here stops the build: the default holds until he says otherwise.

| # | Call | Default taken | What follows a decision |
|---|---|---|---|
| 1 | proxy-cheap.com credentials | the proxy path is built and tested against a local proxy container; the pool is empty | enter the proxies in the dashboard (Proxies, Import) |
| 2 | Search API keys (Brave, Serper) | SearXNG alone; both adapters tested on recorded answers | enter a key in Settings, Search |
| 3 | Inference endpoint, key and model | `json` and `summary` answer that no model is configured; tests use a scripted client | enter them in Settings, LLM, then run the live check |
| 4 | Authentik application and provider at auth.weboost.at | built against a stand-in; development uses a fake admin | redirect URIs and the group are listed in `docs/bootstrap.md` and `.env.example` |
| 5 | Production deploy (Dokploy, Traefik, domain, Data Protection certificate) | agents never deploy | `docs/plan/HANDOVER.md`, release checklist |
| 6 | Which `firecrawl-sdk` release does Outreach use? | contract tests run on 1.0.0 and the latest, which bracket it | add that release to `src/Crawlstone.Tests.SdkFloor` |
| 7 | robots.txt applies to single scrapes too, as the brief says. Firecrawl may scrape pages Crawlstone then refuses. | respected | switch it off in Settings, Fetching, or per your taste for Outreach only through a second instance |
| 8 | Proxies are tested against `https://api.ipify.org/`, a public service that sees their addresses | kept as the default | enter an address of your own in Settings, Proxies |
| 9 | A plain-http proxy that asks for a password and forwards every header hands it to plain-http sites | F6 closes the case of proxies that never ask; this one stays | buy proxies that speak SOCKS5 or https, or accept it |
| 10 | A native crawl ignores query parameters unless told otherwise, so a site that tells its pages apart by `?id=` gives one page | as planned: true on `/api/v1`, false on `/v2` like Firecrawl | set the default to false in `CrawlRequest` |
| 11 | Proxies that take only Digest passwords don't work for plain-http pages | Basic only, as tunnels always were | say so if a proxy seller needs Digest |
| 12 | What a webhook tells | a cancelled job sends nothing, a native page event has no content, a new signing secret counts at once without an overlap | say which of the three should differ |
| 13 | The 32 senders of webhooks are shared per job, not per key, so one key with hundreds of jobs and a slow receiver delays the others by minutes | left so | ask for a limit per key |
| 14 | All `slice/...` branches on origin, about 20 (`slice/S99` was a probe) | left: agents may push but not delete a branch here | delete them on GitHub once those slices are landed |
| 15 | A search whose hits are scraped with a caller's `Authorization` or `Cookie` header | refused with a 400, since the headers would go to every site found (S20 builds it) | say so if a client needs them; other headers pass |
| 16 | Should the dashboard issue keys with an end date? | no, as the plan has only name and limit; the model knows one | say so, and the dialog gets the field |
| 17 | Remove many proxies at once, for example all dead ones after an import | no, one by one, as planned | say so, and the page gets it |
| 18 | The SDK repeats a 408 four times by itself, so a page over its timeout is fetched four times | 408 stays, as Firecrawl has it | say so, and `/v2` answers a status no client repeats |
| 19 | A map lists cached pages that other keys scraped, without their queries | kept, as the plan asks | say so if the clients of one Crawlstone don't trust each other |
| 23 | Consent pages (golem.de, derstandard.at) come back as the page itself | a warning in the answer, nothing is clicked; the page is cached with its warning | say if Crawlstone should decline or accept such dialogs by itself |
| 20 | Actions on a page that redirects to another host, such as `login.example.com` | not run, with a warning: the caller names that address itself | say so if a list of allowed hosts is wanted |
| 21 | Cancelling a job that has already ended doesn't stop its waiting webhook events | left so | say so, and the cancel stops them too |
| 22 | Thumbnails of image hits in the playground | none, links alone: loading them tells foreign sites who looks | say so |
| 24 | A model that hangs or fails in a job | the page stays with a warning, the job ends completed; a waiting call holds no worker of other jobs any more | say if such a job should fail |
| 25 | The cache of sitemaps has no total limit, a site can name 200 files of 2 MB, kept a day | none, as for the page cache | ask for a limit |
| 26 | Metadata of a webhook on `/v2` comes back as texts (`3` as `"3"`) | texts, as native jobs keep them | say so if a receiver compares types |
| 27 | An equal start on `/v2` within 10 s without an idempotency key | is the first job, even when that has ended | say so if repeats must start anew |
| 28 | "Run again" of a job uses its stored headers, actions and webhook, under the member who clicks | yes, the dialog says so | say so, and it starts without them |
| 29 | Chrome's sandbox | `auto`: runs without one, with a warning, where the server allows none | set it to `on` once it works on the server (`docs/operations.md`) |
| 30 | Spans, metrics and logs name no site | the request log has them by request id | say so if traces should carry the host |
| 31 | The update of the tables waits without a limit for an old Crawlstone with an open transaction | no `lock_timeout`; compose stops the old one first | ask for a limit |
| 32 | Revoking a key somebody else has just rotated | refused once, the second click revokes | say so if one click should do |
| 33 | A finished page of one sentence with a script takes 5 s | it waits, since only its words tell it from "Loading" | lower `MaxSettleMs` |
| 34 | Look-alike domains in search hits (`xn--80ak6aa92e.com` reads like apple.com) | shown in Unicode, as planned | say so, and they stay in punycode |
| 35 | Jobs, their events and Wolverine's dead letters are never deleted; their page results are | kept | say how long they should stay |
| 36 | Credits count lower than Firecrawl's (search 1 instead of 2 per 10 hits, a PDF 1 instead of 1 per page), so Outreach's budget of 300 per run lets more through | left so (D110) | lower `WebCreditsPerRun`, or ask for Firecrawl's counting |
| 37 | Who signs out of Crawlstone is signed in again at once with Authentik's default invalidation flow | step 1 of `docs/plan/HANDOVER.md` names the flow that ends the session | choose the flow in Authentik |
| 38 | A proxy whose test can't tell, because the test page is down, is owed no further test | left so | say so if it should be tried again |
| 39 | A proxy changed by somebody else while a new password is typed for it | the password stays with the host, port, user and type it was typed for | say so if the other person's address should count |
| 40 | Some firewalls (Myra: ris.bka.gv.at, destatis.de) refuse Crawlstone its robots.txt with a 503 but would let Chrome read it | Chrome doesn't ask for it, as that can count as going around a block; the page is refused with a sentence that says so | say so, and Chrome may ask |
| 41 | An SDK search with a country of several languages (CH, BE, CA) is searched in the one most of its sites use | as built, with a warning the SDK hides | say so if such a search should have no language |
| 42 | A certificate for Data Protection that is missing at the start | Crawlstone doesn't start and says which one; `Crawlstone__DataProtection__LostCertificates` gives it up for good | say so if it should start without those secrets |
| 43 | A run of the playground when Crawlstone stops | ends with its tab, also when its actions may have sent a form already | say so if it should get the grace period |
| 44 | A dashboard tab after a restart of Crawlstone | reloads by itself; unsaved fields outside a dialog are lost | say so if it should wait for "Reload page" |
| 45 | The pages of a batch or crawl on `/v2` come in the order they were completed, not that of the addresses sent | left so, or a client that reads a running job misses pages | match them by `metadata.sourceURL` |
| 46 | A page with a heading or a link beside "Loading..." | reads as finished, or every short page with a heading takes 5 s longer | say so if safety counts more than speed |
| 47 | A finished page with a menu and one sentence, such as "No results" | waits 5 s, carries a warning and is not cached | lower `MaxSettleMs` |
| 48 | Webhook events while no signing secret is set | wait twelve hours, then are given up | set the secret; say so if they should wait longer |
| 49 | What the main content leaves out | readers' comments below an article, newsletter boxes, consent texts, and cards of a homepage that are mostly links | ask with `mainOnly` false for a page, or say which should stay |
| 50 | The whole test suite takes 9 to 10 minutes on 4 cores, the plan asks for 5 | accepted: it is work, not waiting, and each dear test guards against a page that ends Crawlstone | give the machine more cores |
| 51 | Calls to the model: 16 pages at once, half of them for jobs (`Llm:ConcurrentPages`) | as built; the wait counts into a page's duration, and a call cut off by a stop after 30 s loses a page whose actions ran | set it to what your endpoint bears |
| 52 | A finished page that ships ten times its text as data goes to Chrome on every fetch (erstebank.at, one of 108) | accepted, some 3 s each, since three others came whole only so | say so if speed counts more |
| 53 | Actions after a page went to another site by its own code, such as a sign-in SDK or an identity provider that forwards by script | not run, with a sentence why: it can't be told from a page that carries a password away | request the address of the login itself, or go there with a `script` action |
| 54 | Typing into a frame of another site (a payment or login frame) | refused | request the frame's address itself |
| 55 | Callers' logins sent through an `https` proxy before 2026-12-23 were readable at that proxy (`reports/S28E-4.md`), fixed | nothing to do, since no Crawlstone is deployed as far as the ledger knows | if one ran with such a proxy, change those logins |
| 56 | What an error thrown by a `script` action said | told by kind and line, not by its words, since they can hold a password | return the words from the script |
| 57 | A page that floods Chrome with messages or requests (5,000 requests, 10 million characters) | ended with a 422, though its text may have been there | say so if a warning should do |
| 58 | A page whose answer breaks off halfway | an error (502), as over plain HTTP: a second try often brings all of it | say so if half a page with a warning is better |
| 59 | A page still loading after half of the time that is left, 30 s of 60 | comes back as it is, unfinished, with a warning; after four fifths where the caller waits for an element or an action runs | give such pages a longer `timeoutMs` |
| 60 | A dashboard tab whose line was away for minutes | is loaded anew; with typed text in an open dialog it waits for a reload by hand | say so if it should do something else |
| 61 | With two instances of Crawlstone, a key changed on one shows on an open page of the other only at its next request | left so, one instance is planned; a conflict is refused all the same | say so if you run two |
| 62 | A page whose tab the kernel ends because the memory ran out | fails with "crashed the browser's tab" and is not tried again, in a job neither (`docs/operations.md`). In 4 GB, 4 pages of 20 heavy frames fit at once | give the container more memory; or say so, and such a page without actions is tried once more, alone |
