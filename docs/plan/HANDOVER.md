# Handover

For Maxi. Written on 2026-12-22 against `main` at `4c3822f`, while the last fixes were still being built. It is
brought up to date once more at the very end.

Everything here was run on a rehearsal of production: the image and `docker-compose.yml` of this repository, behind a
Traefik 3.6 with https, with a real Authentik 2026.8.7. What could not be run says **not run**.

**Open** means: not finished when this was written. Codes such as F21 or S28E beside it are pieces of the build.
`ledger/master-sequence.md` lists them, and `ledger/reports/` tells how each one ended.

**The three things to know first**

1. **Some homepages lose their text without a warning** (**open**, F21 and F22). Flint can take a menu, teasers or
   "Loading..." for the content. Until that is fixed, ask for the whole page: `"content":{"mainOnly":false}` on
   `/api/v1`, `"onlyMainContent":false` on `/v2`, or **Main content only** switched off in the playground.
2. **Take a version from `4c3822f` on.** In images built from an older one every page of the dashboard is blank.
3. **The new Outreach repository doesn't call Firecrawl.** Only the old application does, so only that one can be
   [pointed at Flint](#outreach).

- [What Flint can do](#what-flint-can-do)
- [The way to production](#the-way-to-production)
- [Outreach](#outreach)
- [What is yours to decide](#what-is-yours-to-decide)
- [What nobody could test without you](#what-nobody-could-test-without-you)
- [The definition of done](#the-definition-of-done)

## What Flint can do

| | Through `/api/v1` | Through `/v2`, as Firecrawl | In the dashboard |
|---|---|---|---|
| **Scrape** a page to markdown, HTML, raw HTML, links, images, screenshot, JSON, summary; PDF and Word too | yes | yes | Playground |
| **Actions** before it reads: click, type, press, scroll, wait, script, screenshot, PDF | yes | yes | Playground |
| **Search** the web, news and images, and scrape the hits | yes | yes | Playground |
| **Crawl** a site, scrape a **batch**, with webhooks | yes | yes | Jobs: follow, cancel, run again |
| **Map** the addresses of a site | yes | yes | no |

A page is asked for over plain HTTP first. When the answer looks blocked or empty, Chrome loads it, and then, where
you have entered proxies, a proxy tries. The answer and the page Request log say which way it came.

The dashboard also issues, rotates and revokes keys, tests proxies, changes every setting that needs no restart, and
says in Audit log who changed what.

### What it can't do

- **Not built, as the brief says:** change monitors, Agent, Interact, several tenants, credits. Also not: `/v1` of
  Firecrawl, `/v2/parse` (uploads), `/v2/extract`, the formats `branding` and `changeTracking`, text recognition in
  scanned PDFs. [99-roadmap.md](99-roadmap.md) says what each would take.
- **It doesn't solve CAPTCHAs** and doesn't hide that it is a program. Sites that defend themselves stay closed
  without good proxies.
- **One instance only.** Limits per key and per site count inside the process and start anew with it.

### What will surprise you

- **robots.txt counts for single pages too.** Firecrawl may fetch pages that Flint refuses.
- **A page can be two days old.** Answers are cached for 48 hours unless the request says otherwise
  (`"cache":{"maxAgeMs":0}` on `/api/v1`, `"maxAge":0` on `/v2`). All keys share the cache.
- **A site's own error is a success.** A 404 of the site comes back as a page with `statusCode` 404.
- **`json` and `summary` need a language model.** Without one a request for them alone fails.
- **`maxDepth` of a crawl isn't exact.** A page counts with the depth of the way it was first found on, so two runs
  can differ at the edge.
- **`zeroDataRetention`, an option of `/v2`, is not zero.** The page stays out of the cache, but the request log keeps
  its address or the query, and a job keeps its pages until they expire.
- **A consent page can come back as the page.** Flint leaves out many cookie banners. But some sites answer with
  nothing except their consent page, and Flint clicks nothing.

### Actions that send something

- **They run once.** After the first one has begun, Flint never tries the page again.
- **Chrome may still send a form twice.** It repeats a request by itself when a connection breaks without an answer.
  Flint prevents that for a form it sends, with two gaps: a page that has other traffic at the same moment, and a
  script of the caller that sends data over https with `fetch`. Don't let an action trigger what must never happen
  twice.
- **They belong to the site you name.** When the address leads to another site, no action runs and a warning says so.
  `www.` in front makes no difference. For a login, name the address of the login page itself.
- **Where your own click leads, the next actions follow.** If a page leaves for another site by itself, nothing more is
  typed or clicked, and the answer says so. But if your click, key or script leads straight to another site, Flint
  types there, a password too. So name only links and buttons whose target you know.
- **In a crawl they run on the named site alone.** Pages elsewhere are read without them, and the job warns of it.
- **No secrets in selectors.** Up to 100 characters of a selector stand in error messages and in the request log.

## The way to production

Allow an hour. Each step ends with a check: go on only when it holds. [operations.md](../operations.md) has the
reasons and the details.

Agents never deployed anything. Dokploy itself was **not run**; steps 4 to 6 were run with docker compose and the
labels that Dokploy would write.

You need: a server with linux/amd64 and 8 GB of memory, with Dokploy and its Traefik; a domain that points to it; and
the rights of an administrator in Authentik. Below, `flint.example.com` stands for the domain.

### 1. Authentik: the group and the application

1. **Directory, Groups, New Group:** create `flint-admins` and add yourself. Add people directly: Authentik names only
   a person's own groups, not the groups above them.
2. **Applications, Applications, New Application.** Name `Flint`, slug `flint`.
3. **Choose a Provider:** OAuth2/OpenID.
4. **Configure Provider:**
   - Authorization Flow: `default-provider-authorization-implicit-consent`
   - Client Type: Confidential, as it is
   - copy the Client ID and the Client Secret
   - Redirect URIs, twice Add entry. Choose the type first, since a change of it empties the address:

     | Mode | Type | Address |
     |---|---|---|
     | Strict | Authorization | `https://flint.example.com/signin-oidc` |
     | Strict | Post Logout | `https://flint.example.com/signout-callback-oidc` |

   - Advanced flow settings, Invalidation Flow: `default-invalidation-flow`, if "Sign out" in Flint should also end
     the session at Authentik. With the default a person who signs out of Flint is signed in again at the next click.
5. Leave the rest, then **Create Application**.

**Check:**

```bash
curl -s https://auth.weboost.at/application/o/flint/.well-known/openid-configuration | head -c 100
```

It shows `"issuer": "https://auth.weboost.at/application/o/flint/"`. That text, https and the slash at the end
included, is the authority of step 3.

### 2. The certificate

It encrypts the keys that protect sessions and secrets in the database. Make it on your own machine:

```bash
openssl req -x509 -newkey rsa:3072 -noenc -days 3650 -subj "/CN=flint-data-protection" -keyout key.pem -out cert.pem
openssl pkcs12 -export -inkey key.pem -in cert.pem -out flint.p12 -passout pass:<password>
base64 -w0 flint.p12
shred -u key.pem cert.pem
```

**Check:** the third command printed one long line of about 4,500 characters. Put `flint.p12` and its password into
your password manager. Whoever loses them must enter every secret in the dashboard again.

### 3. The environment

In Dokploy, create a service of type **Docker Compose** (not Stack) from this repository, with the path
`docker-compose.yml`, and switch on **Isolated Deployments** in its settings. Dokploy needs access to the repository
on GitHub for that. The environment of the service, each `<…>` replaced:

```bash
POSTGRES_PASSWORD=<what `openssl rand -hex 32` prints>
SEARXNG_SECRET=<what it prints the second time>
Flint__Authentik__Authority=https://auth.weboost.at/application/o/flint/
Flint__Authentik__ClientId=<from step 1>
Flint__Authentik__ClientSecret=<from step 1>
Flint__DataProtection__Certificate__Pkcs12=<the long line of step 2>
Flint__DataProtection__Certificate__Password=<from step 2>
Flint__PublicUrl=https://flint.example.com
```

- Take such hex texts for all passwords, that of the certificate too. `$`, ` #`, `;` and quotes have a meaning on the
  way.
- The Postgres password counts from the first start on. Later it has to change in Postgres as well.
- Without `Flint__PublicUrl` the webhooks of `/v2` jobs carry paths to screenshots instead of links.
- If the server stands behind a NAT, also set `Flint__Fetching__RefusedAddresses__0=<its public address>`. Otherwise
  whoever has a key can have pages fetched from services that trust that address.

**Check:** no value is in `<` and `>` any more.

### 4. The domain and the first start

In the tab Domains add `flint.example.com`: service `flint`, port `8080`, https with a certificate. Deploy.

**Check:**

```bash
curl https://flint.example.com/health/ready    # Healthy
```

If not, look for `ERROR:` in the log of the container `flint`. A missing or wrong setting is told there. If the
deployment itself failed because a port is taken, set `FLINT_PORT`, `POSTGRES_PORT` or `SEARXNG_PORT` to a free one.

### 5. Traefik's network

Flint has to know from whom to believe that a request came over https. Look on the server. `docker ps` has the
container's name, and usually it is in one network only:

```bash
docker inspect <flint container> -f '{{range $name, $n := .NetworkSettings.Networks}}{{$name}} {{end}}'
docker network inspect <the one that Traefik is in too> -f '{{range .IPAM.Config}}{{.Subnet}} {{end}}'
```

Add the range to the environment, such as `Flint__ForwardedHeaders__KnownNetworks__0=172.20.0.0/16`, and deploy again.

**Check:**

```bash
curl -s -o /dev/null -w '%{redirect_url}\n' https://flint.example.com/ | grep -o 'redirect_uri=[^&]*'
curl -s -o /dev/null -w '%{http_code}\n' https://flint.example.com/_framework/blazor.web.js
```

The first says `redirect_uri=https%3A%2F%2F…`. With `http%3A` the range is wrong. The second says `200`. With `404`
the version is too old, and every page stays blank.

### 6. Sign in, and the first key

1. Open `https://flint.example.com` and sign in. **Check:** the page Activity with its menu. "No access" means that
   you are not in `flint-admins`: add yourself, sign out, sign in.
2. **API keys, Issue key.** Give a name and press **Issue key**, then **Copy**, then **I have stored it**, which wakes
   up after the copy. The key is shown this once.
3. **Check** the three ways to fetch, with the key:

   ```bash
   key=flint_…
   api() { curl -sS "https://flint.example.com/api/v1/$1" -H "Authorization: Bearer $key" -H 'Content-Type: application/json' -d "$2"; }
   api scrape '{"url":"https://example.com"}'
   api scrape '{"url":"https://example.com","formats":["markdown",{"type":"screenshot"}]}'
   api search '{"query":"postgres documentation","limit":3}'
   curl https://flint.example.com/health/ready
   ```

   The first has `markdown` in it. The second says `"rung":"browser"`, and its screenshot link opens. The third has
   three hits. The last says `Healthy` again: `Degraded` means that Chrome runs without its
   [sandbox](../operations.md#chromes-sandbox).

Once it says `Healthy` after a screenshot, set `Flint__Browser__Sandbox=on` in the environment. Then an update of the
server can't take the sandbox away unnoticed.

### 7. SearXNG

It runs already. **Check:** Settings, Search, **Test SearXNG** says "SearXNG answered in … s."

Its hits come from public search engines, which refuse some servers. If it finds nothing, use Brave or Serper: on the
same page, at **Brave API key** or **Serper API key**, press **Set value**, enter the key, **Save**. Then **Test
Brave** or **Test Serper** appears. Both were **not run** with a real key.

### 8. Proxies, when you have them

1. **Proxies, Import.** Paste one per line, `http://user:password@host:port`. Lines like `host:port:user:password`
   work too. Choose **Type** and **Country**, press **Preview**, then **Import**.
2. **Check:** each line of the table goes to **Available** by itself. Flint tests a new proxy against
   `https://api.ipify.org/`.
3. **Check** a page through one, with `key` and `api` of step 6:

   ```bash
   api scrape '{"url":"https://example.com","request":{"proxy":"always"},"cache":{"maxAgeMs":0}}'
   ```

   It says `"rung":"proxyHttp"`, or `proxyBrowser` for a page that needs Chrome.

From then on Flint takes a proxy only where a site refuses it (Settings, Proxies, **Use proxies**). The rehearsal had
a proxy of its own; one that was bought was **not run**.

### 9. The language model, when you have one

1. **Settings, LLM:** fill in **Address** (such as `https://api.openai.com/v1`), **API key** (**Set value**) and
   **Model**. Each is saved on its own.
2. **Check:** **Test model** says that it answered. "Not in the form it was asked for" means: try another **Structured
   output**.
3. **Check** a page: `api scrape '{"url":"https://example.com","formats":["summary"]}'`

A real model was **not run**, only a stand-in that speaks the same protocol.

### 10. Backup and watching

1. Nothing backs up the database by itself. Have Dokploy or cron run this every day, and keep the file apart from the
   certificate:

   ```bash
   docker exec <postgres container> pg_dump -U flint -Fc flint > flint.dump
   ```

   **Check:** this prints a number above 30. Then [restore](../operations.md#backup-and-restore) one while nothing
   depends on it.

   ```bash
   docker exec -i <postgres container> pg_restore -l < flint.dump | grep -c 'TABLE DATA'
   ```

2. Point your monitoring at `/health/ready`, by the status code.
3. If you have a collector, set `OTEL_EXPORTER_OTLP_ENDPOINT`. While nothing arrives there, Flint's log warns
   once an hour.
4. Keep the certificate and its password apart from the database: without them the stored secrets are lost. It needs no
   change; to replace it all the same, follow [New certificate](../operations.md#new-certificate), and nothing is lost.

## Outreach

**The new Outreach** (Maxi10022/outreach) has no call to Firecrawl. Its decision D-05 still leaves open how it will
search the web. Flint is one answer, and has to be built in there.

**The old application** calls Firecrawl with a key from `WebResearch:ApiKey`. Nobody here could read its code. Look
there first:

```bash
git grep -n -i -E 'firecrawl|WebResearch|WebCredits|creditsUsed|api\.firecrawl'
```

| You find | It means |
|---|---|
| `PackageReference … firecrawl-sdk` | it can switch. All 30 releases, 1.0.0 to 1.17.0, were run against Flint and work |
| `api.firecrawl.dev/v1`, or an `HttpClient` of its own | it can't switch by settings. Flint has no `/v1` and answers 401 there, even with a good key |

### Switch

1. In Flint issue a key named `Outreach`.
2. Give Outreach two settings. No code changes:

   ```bash
   FIRECRAWL_API_URL=https://flint.example.com    # without /v2 at the end
   WebResearch__ApiKey=flint_…
   ```

   The SDK reads the first by itself, unless the code passes an `apiUrl`. Then change it there.
3. Restart Outreach.

**Check:** let it search and read a page. In Flint both stand in Request log with `Outreach` as the caller. The same
was run here with a small program on `firecrawl-sdk` 1.17.0.

### Go back

Remove `FIRECRAWL_API_URL`, put the Firecrawl key back into `WebResearch__ApiKey`, restart. Nothing else was changed,
and Flint keeps nothing that Outreach needs. Keep the Firecrawl account until you no longer want to go back.

### What will differ

- **Searches for Austria find German sites.** With SearXNG the SDK's country has no effect, and the SDK hides the
  warning. **Open** (S28E). Brave or Serper take the country themselves.
- **Pages closed by robots.txt fail** with 403, LinkedIn among them.
- **Budgets last longer.** Flint counts 1 credit where Firecrawl counts 2 for a search or one per page of a PDF. Look
  at `ChatRun:WebCreditsPerRun` (300).
- **A slow page is asked for four times.** The SDK repeats a timeout by itself. With 60 seconds that takes some four
  minutes.
- **Errors have Flint's own codes**, such as `DNS_FAILED` or `ROBOTS_DENIED`. The type stays `FirecrawlException`.

## What is yours to decide

Nothing here stops you: each has a default that works. The numbers are those of `ledger/owner-calls.md`; a dash stands
for one that is not in that list.

### Decide before the first real use

| # | Question | Now | Another decision |
|---|---|---|---|
| 5 | Deploying | agents never do | the steps above |
| 4 | The Authentik application | not made | step 1 |
| 1 | Proxies of proxy-cheap.com | none. Sites that refuse Flint stay closed | step 8 |
| 3 | A language model | none. `json` and `summary` don't work | step 9 |
| 2 | A key of Brave or Serper | none, SearXNG alone | step 7 |
| 6 | Which `firecrawl-sdk` does Outreach use? | unknown, but all releases work | nothing to change |
| 7 | Does robots.txt count for single pages? | yes, as your brief says | Settings, Fetching, **Respect robots.txt** off. It counts for all callers |
| 29 | Must Chrome have its sandbox? | no: where the server refuses one, it runs without and warns | `Flint__Browser__Sandbox=on`: such pages fail instead. Advised |
| — | How old may a page be? | 48 hours when the request doesn't say, kept for 7 days, shared by all keys | Settings, Cache |
| — | Who loses access when? | someone taken out of `flint-admins` keeps it until the session ends, 12 hours at most | code: a shorter session, or asking Authentik in between |
| 15 | May a search that scrapes send `Authorization` or `Cookie` along? | no, 400. They would go to every site found. Other headers do go out, an `X-Api-Key` too | code |

### Worth a thought

| # | Question | Now | Another decision |
|---|---|---|---|
| 18 | The SDK repeats a timeout (408) four times | 408, as Firecrawl | code: another status for `/v2` |
| — | Typeshift, which your brief names | not used. Its answers have a shape fixed in code, while a caller of `json` brings its own. Flint asks the model through Microsoft.Extensions.AI | an Agent would bring it in |
| — | Credits count lower than Firecrawl's | 1 for a search and for each page | code, if a budget depends on it |
| 23 | Consent pages come back as the page | nothing is clicked. The warning is **open** (F15) | code: Flint declines or accepts by itself |
| 24 | A model that fails on every page of a job | the job still ends as completed, with warnings; each call can hold a worker for 90 seconds | code; the wait is Settings, LLM, **Timeout** |
| 8 | Proxies are tested against `api.ipify.org`, which sees their addresses | yes | Settings, Proxies, **Test page** |
| 9 | A plain-http proxy that forwards every header hands its password to plain-http sites | accepted | buy proxies that speak SOCKS5 or https |
| 10 | Does a crawl treat `?id=1` and `?id=2` as one page? | yes on `/api/v1`, no on `/v2/crawl`. A map does on both | each caller can send `"ignoreQueryParameters":false`; another default is code |
| 12 | What a webhook tells | a cancelled job of `/api/v1` sends nothing, one of `/v2` sends `completed`; page events of `/api/v1` have no content; a new signing secret counts at once | code |
| 19 | A map lists pages that other keys scraped, without their queries | yes | code, if your callers don't trust each other |
| 20 | Actions on a page that leads to another site | not run, with a warning | code: a list of allowed sites |
| 35 | Jobs, their events and undeliverable messages | never deleted; their pages go after 24 hours | Settings, Jobs, **Results** for the pages; code for the rest |
| — | How long the rest is kept | request log 30 days, files 24 hours, audit log forever | Settings, Retention |
| — | May webhooks go to plain http? | yes | Settings, Webhooks, **Allow http** |
| 14 | Old `slice/…` branches on GitHub | about 20 are left, agents may not delete them | delete them once the build has ended |

### Small ones

| # | Question | Now | Another decision |
|---|---|---|---|
| 11 | Proxies that take only Digest passwords | don't work for plain-http pages | code |
| 13 | 32 webhooks are sent at once, shared per job, not per key | one key with hundreds of jobs can delay others | code: a limit per key |
| 16 | Keys with an end date | not offered in the dashboard | code: a field in the dialog |
| 17 | Removing many proxies at once | one by one | code |
| 21 | Cancelling a job that has ended doesn't stop its waiting webhooks | left so | code |
| 22 | Thumbnails of images in the playground | links only, since loading them tells the sites who looks | code |
| 25 | The cache of sitemaps has no total limit | none, gone after a day | code; Settings, Cache switches all caching off |
| 26 | Webhook metadata on `/v2` comes back as texts, `3` as `"3"` | so | code |
| 27 | The same job started twice on `/v2` within 10 seconds | is the first one, even when it has ended | code |
| 28 | "Run again" uses the stored headers, actions and webhook | yes, the dialog says so | code |
| 30 | Traces, metrics and logs name no site | the request log does | code, if traces should |
| 31 | An update of the tables waits for an old Flint that still runs | without a limit | code; compose stops the old one first |
| 32 | Revoking a key that somebody has just rotated | takes a second click | code |
| 33 | A page of one sentence with a script takes 5 seconds | it waits for more text | Settings, Browser, **Longest wait for quiet** |
| 34 | Look-alike domains in search hits are shown in readable letters | yes | code: show the raw name |
| — | Proxy lines whose login could be an address | refused at the import | write them as `http://user:password@host:port` |
| — | Callers without a key | have no limit, each wrong key costs a query | Traefik's rate limit |
| — | Wikipedia in SearXNG | left out, since it wants a contact address | `deploy/searxng/settings.yml` |

## What nobody could test without you

| What | How far it got | Who finds out how |
|---|---|---|
| Your Authentik | the whole sign-in, "No access" and the sign-out with an Authentik 2026.8.7 of our own | step 6 |
| Dokploy | the same compose file behind a Traefik 3.6 | steps 3 to 5 |
| Ubuntu's AppArmor, which can refuse Chrome its sandbox | the sandbox works in the rehearsal's container | step 6, `Healthy` or `Degraded` |
| A bought proxy, and a site that refuses Flint, opened through it | proxies in containers of our own, over http and SOCKS5. Those over https have no test yet | step 8 |
| A real language model | stand-ins | step 9 |
| Brave and Serper with a key | recorded answers; Brave refused a made-up key as it should. Serper was never asked at all | step 7 |
| Outreach itself | 30 SDK releases with a program that calls as it might | the switch above |
| A webhook to a receiver on the internet with a trusted certificate | receivers of our own | the first job with one |
| Weeks of running, and more load | 300 scrapes at once: 216 answered, 84 were told to wait (429). No test over many hours | watch the memory in the first weeks |
| Browsers other than Chrome, screen readers | keyboard and an automatic check (axe) | you, now and then |

## The definition of done

The nine points of [00-cto-plan.md](00-cto-plan.md) §13.

| # | Point | State | Evidence |
|---|---|---|---|
| 1 | Everything of the brief's §2 works through both APIs | **open** | it is all built, and scrape, search, crawl, map, screenshot and summary ran in the rehearsal. Open are pages that lose their text (F21, F22), pictures and walls (F15), typing into another site (F18) |
| 2 | The contract tests pass with `firecrawl-sdk` 1.0.0 and the latest | done | 41 of 41 on 1.0.0 in `src/Flint.Tests.SdkFloor`; the same tests on 1.17.0 in the suite. All 30 releases by hand: `ledger/reports/S29B-2.md` |
| 3 | Build and format clean, three green suites in a row | **open** | build and format are clean. The whole suite once on `a824342`: 6,266 tests, 18 skipped, 2 red under load and green alone. Three in a row come at the end (S28) |
| 4 | Every page passed the UX check | **open** | screenshots and verdicts in `docs/qa/S09`, `S21` to `S26`. S28D still changes components that all pages use |
| 5 | The security tests pass | done | `src/Flint.Tests/Security/`, `ledger/reports/S28A.md` |
| 6 | `docker compose up` in a clean checkout serves the dashboard, scrapes a page with a script and searches | done | the rehearsal, and once more by the guide alone: `ledger/reports/S29B-3.md`; the dashboard: `S30A-2.md` there |
| 7 | The live test ran against real sites | done, a last one follows | 126 addresses: `docs/qa/live/S29A-sites.md`; 68 more: `docs/qa/live/S29B-sites.md`. The last one is S29 |
| 8 | Every finding is fixed or ruled on, every owner call is listed | **open** | `ledger/decisions.md`; F15, F18, F20 to F23, S28C, S28D and S28E are at work. The owner calls are listed above |
| 9 | This handover with the steps to production and to Outreach | done | this file |
