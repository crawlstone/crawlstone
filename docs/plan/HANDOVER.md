# Handover

For Maxi. What stands here was run on a rehearsal of production: the image and `docker-compose.yml` of this repository,
behind a Traefik 3.6 with https, with a real Authentik 2026.8.7. What could not be run says **not run**.
`ledger/reports/` tells how each piece of the build ended.

**Before you go live, decide or provide** (details [below](#what-is-yours-to-decide)): the Authentik application, the
deployment with its Data Protection certificate, a model endpoint, proxies, search keys, and for Outreach its
`firecrawl-sdk` version and whether robots.txt counts for it.

- [What Crawlstone can do](#what-crawlstone-can-do)
- [The way to production](#the-way-to-production)
- [Outreach](#outreach)
- [What is yours to decide](#what-is-yours-to-decide)
- [What nobody could test without you](#what-nobody-could-test-without-you)
- [The definition of done](#the-definition-of-done)

## What Crawlstone can do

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

- **robots.txt counts for single pages too.** Firecrawl may fetch pages that Crawlstone refuses.
- **A page can be two days old.** Answers are cached for 48 hours unless the request says otherwise
  (`"cache":{"maxAgeMs":0}` on `/api/v1`, `"maxAge":0` on `/v2`). All keys share the cache.
- **A site's own error is a success.** A 404 of the site comes back as a page with `statusCode` 404.
- **`json` and `summary` need a language model.** Without one a request for them alone fails.
- **`maxDepth` of a crawl isn't exact.** A page counts with the depth of the way it was first found on, so two runs
  can differ at the edge.
- **`zeroDataRetention`, an option of `/v2`, is not zero.** The page stays out of the cache, but the request log keeps
  its address or the query, and a job keeps its pages until they expire.
- **A consent page can come back as the page,** with a warning. Crawlstone leaves out many cookie banners, but some
  sites answer with nothing except their consent page, and Crawlstone clicks nothing.
- **A slow page may come back unfinished.** Still loading after half of the time, 30 s of 60, it is returned as it is,
  with a warning. A longer `timeoutMs` gives it more.
- **Main content leaves some things out:** readers' comments, newsletter boxes, consent texts, cards of a homepage that
  are mostly links. Ask for the whole page with `"content":{"mainOnly":false}`, on `/v2` `"onlyMainContent":false`.

### Actions that send something

- **They run once.** After the first one has begun, Crawlstone never tries the page again.
- **Chrome may still send a form twice.** It repeats a request by itself when a connection breaks without an answer.
  Crawlstone prevents that for a form it sends, with two gaps: a page that has other traffic at the same moment, and a
  script of the caller that sends data with `fetch`. Don't let an action trigger what must never happen
  twice.
- **They belong to the site you name.** When the address leads to another site, no action runs and a warning says so.
  `www.` in front makes no difference. For a login, name the address of the login page itself.
- **Where your own click leads, the next actions follow.** If a page leaves for another site by itself, nothing more is
  typed or clicked, and the answer says so. But if your click, key or script leads straight to another site, Crawlstone
  types there, a password too. So name only links and buttons whose target you know.
- **In a crawl they run on the named site alone.** Pages elsewhere are read without them, and the job warns of it.
- **After another site took over, nothing runs.** When a page goes to another site by its own code, such as a sign-in
  SDK or an identity provider that forwards by script, the next actions don't run, and the answer says why. Ask for the
  login's own address, or go there with a `script` action. Typing into a frame of another site, such as a payment or
  login frame, is refused; request the frame's address itself.
- **A `script` action may `return` a value.** One that throws is told by the kind of error and its line, never by its
  words, which can hold a password. Return the words if you need them.
- **No secrets in selectors.** Up to 100 characters of a selector stand in error messages and in the request log.

## The way to production

Allow an hour. Each step ends with a check: go on only when it holds. [operations.md](../operations.md) has the
reasons and the details.

Agents never deployed anything. Dokploy itself was **not run**; steps 4 to 6 were run with docker compose and the
labels that Dokploy would write.

You need: a server with linux/amd64 and 8 GB of memory, with Dokploy and its Traefik; a domain that points to it; and
the rights of an administrator in Authentik. Below, `crawlstone.example.com` stands for the domain.

### 1. Authentik: the group and the application

1. **Directory, Groups, New Group:** create `crawlstone-admins` and add yourself. Add people directly: Authentik names
   only a person's own groups, not the groups above them.
2. **Applications, Applications, New Application.** Name `Crawlstone`, slug `crawlstone`.
3. **Choose a Provider:** OAuth2/OpenID.
4. **Configure Provider:**
   - Authorization Flow: `default-provider-authorization-implicit-consent`
   - Client Type: Confidential, as it is
   - copy the Client ID and the Client Secret
   - Redirect URIs, twice Add entry. Choose the type first, since a change of it empties the address:

     | Mode | Type | Address |
     |---|---|---|
     | Strict | Authorization | `https://crawlstone.example.com/signin-oidc` |
     | Strict | Post Logout | `https://crawlstone.example.com/signout-callback-oidc` |

   - Advanced flow settings, Invalidation Flow: `default-invalidation-flow`, if "Sign out" in Crawlstone should also end
     the session at Authentik. With the default a person who signs out of Crawlstone is signed in again at the next
     click.
5. Leave the rest, then **Create Application**.

**Check:**

```bash
curl -s https://<your Authentik host>/application/o/crawlstone/.well-known/openid-configuration | head -c 100
```

It shows `"issuer": "https://<your Authentik host>/application/o/crawlstone/"`. That text, https and the slash at the end
included, is the authority of step 3.

### 2. The certificate

It encrypts the keys that protect sessions and secrets in the database. Make it on your own machine:

```bash
openssl req -x509 -newkey rsa:3072 -noenc -days 3650 -subj "/CN=crawlstone-data-protection" -keyout key.pem -out cert.pem
openssl pkcs12 -export -inkey key.pem -in cert.pem -out crawlstone.p12 -passout pass:<password>
base64 -w0 crawlstone.p12
shred -u key.pem cert.pem
```

**Check:** the third command printed one long line of about 4,500 characters. Put `crawlstone.p12` and its password into
your password manager. Whoever loses them must enter every secret in the dashboard again.

### 3. The environment

In Dokploy, create a service of type **Docker Compose** (not Stack) from this repository, with the path
`docker-compose.yml`, and switch on **Isolated Deployments** in its settings. Dokploy needs access to the repository
on GitHub for that. The environment of the service, each `<…>` replaced:

```bash
POSTGRES_PASSWORD=<what `openssl rand -hex 32` prints>
SEARXNG_SECRET=<what it prints the second time>
Crawlstone__Authentik__Authority=https://<your Authentik host>/application/o/crawlstone/
Crawlstone__Authentik__ClientId=<from step 1>
Crawlstone__Authentik__ClientSecret=<from step 1>
Crawlstone__DataProtection__Certificate__Pkcs12=<the long line of step 2>
Crawlstone__DataProtection__Certificate__Password=<from step 2>
Crawlstone__PublicUrl=https://crawlstone.example.com
```

- Take such hex texts for all passwords, that of the certificate too. `$`, ` #`, `;` and quotes have a meaning on the
  way.
- The Postgres password counts from the first start on. Later it has to change in Postgres as well.
- Without `Crawlstone__PublicUrl` the webhooks of `/v2` jobs carry paths to screenshots instead of links.
- If the server stands behind a NAT, also set `Crawlstone__Fetching__RefusedAddresses__0=<its public address>`.
  Otherwise whoever has a key can have pages fetched from services that trust that address.

**Check:** no value is in `<` and `>` any more.

### 4. The domain and the first start

In the tab Domains add `crawlstone.example.com`: service `crawlstone`, port `8080`, https with a certificate. Deploy.

**Check:**

```bash
curl https://crawlstone.example.com/health/ready    # Healthy
```

If not, look for `ERROR:` in the log of the container `crawlstone`. A missing or wrong setting is told there. If the
deployment itself failed because a port is taken, set `CRAWLSTONE_PORT`, `POSTGRES_PORT` or `SEARXNG_PORT` to a free
one.

### 5. Traefik's network

Crawlstone has to know from whom to believe that a request came over https. Look on the server. `docker ps` has the
container's name, and usually it is in one network only:

```bash
docker inspect <crawlstone container> -f '{{range $name, $n := .NetworkSettings.Networks}}{{$name}} {{end}}'
docker network inspect <the one that Traefik is in too> -f '{{range .IPAM.Config}}{{.Subnet}} {{end}}'
```

Add the range to the environment, such as `Crawlstone__ForwardedHeaders__KnownNetworks__0=172.20.0.0/16`, and deploy
again.

**Check:**

```bash
curl -s -o /dev/null -w '%{redirect_url}\n' https://crawlstone.example.com/ | grep -o 'redirect_uri=[^&]*'
curl -s -o /dev/null -w '%{http_code}\n' https://crawlstone.example.com/_framework/blazor.web.js
```

The first says `redirect_uri=https%3A%2F%2F…`. With `http%3A` the range is wrong. The second says `200`. With `404`
the version is too old, and every page stays blank.

### 6. Sign in, and the first key

1. Open `https://crawlstone.example.com` and sign in. **Check:** the page Activity with its menu. "No access" means that
   you are not in `crawlstone-admins`: add yourself, sign out, sign in.
2. **API keys, Issue key.** Give a name and press **Issue key**, then **Copy**, then **I have stored it**, which wakes
   up after the copy. The key is shown this once.
3. **Check** the three ways to fetch, with the key:

   ```bash
   key=crawlstone_…
   api() { curl -sS "https://crawlstone.example.com/api/v1/$1" -H "Authorization: Bearer $key" -H 'Content-Type: application/json' -d "$2"; }
   api scrape '{"url":"https://example.com"}'
   api scrape '{"url":"https://example.com","formats":["markdown",{"type":"screenshot"}]}'
   api search '{"query":"postgres documentation","limit":3}'
   curl https://crawlstone.example.com/health/ready
   ```

   The first has `markdown` in it. The second says `"rung":"browser"`, and its screenshot link opens. The third has
   three hits. The last says `Healthy` again: `Degraded` means that Chrome runs without its
   [sandbox](../operations.md#chromes-sandbox).

Once it says `Healthy` after a screenshot, set `Crawlstone__Browser__Sandbox=on` in the environment. Then an update of
the server can't take the sandbox away unnoticed.

### 7. SearXNG

It runs already. **Check:** Settings, Search, **Test SearXNG** says "SearXNG answered in … s."

Its hits come from public search engines, which refuse some servers. If it finds nothing, use Brave or Serper: on the
same page, at **Brave API key** or **Serper API key**, press **Set value**, enter the key, **Save**. Then **Test
Brave** or **Test Serper** appears. Both were **not run** with a real key.

### 8. Proxies, when you have them

1. **Proxies, Import.** Paste one per line, `http://user:password@host:port`. Lines like `host:port:user:password`
   work too. Choose **Type** and **Country**, press **Preview**, then **Import**.
2. **Check:** each line of the table goes to **Available** by itself. Crawlstone tests a new proxy against
   `https://api.ipify.org/`.
3. **Check** a page through one, with `key` and `api` of step 6:

   ```bash
   api scrape '{"url":"https://example.com","request":{"proxy":"always"},"cache":{"maxAgeMs":0}}'
   ```

   It says `"rung":"proxyHttp"`, or `proxyBrowser` for a page that needs Chrome.

From then on Crawlstone takes a proxy only where a site refuses it (Settings, Proxies, **Use proxies**). The rehearsal
had a proxy of its own; one that was bought was **not run**.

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
   docker exec <postgres container> pg_dump -U crawlstone -Fc crawlstone > crawlstone.dump
   ```

   **Check:** this prints a number above 30. Then [restore](../operations.md#backup-and-restore) one while nothing
   depends on it.

   ```bash
   docker exec -i <postgres container> pg_restore -l < crawlstone.dump | grep -c 'TABLE DATA'
   ```

2. Point your monitoring at `/health/ready`, by the status code.
3. If you have a collector, set `OTEL_EXPORTER_OTLP_ENDPOINT`. While nothing arrives there, Crawlstone's log warns
   once an hour.
4. Keep the certificate and its password apart from the database: without them the stored secrets are lost. It needs no
   change; to replace it all the same, follow [New certificate](../operations.md#new-certificate), and nothing is lost.

### After the start, and at every update

- **Memory:** at least 4 GB for Crawlstone (`CRAWLSTONE_MEMORY`), 8 GB for the server. Pending: the memory of Chrome,
  one process per origin, measured in the built image.
- **Stop the old Crawlstone first.** A start builds new indexes and tables without a time limit. Compose does this.
- **Stop times:** Docker's limit (`CRAWLSTONE_STOP_SECONDS`, 45) has to be 15 seconds above
  `Crawlstone__Shutdown__GracePeriod`. [operations.md](../operations.md) has the other limits.
- **Webhooks** need a server that reaches the receivers. The signing secret is made at the first start.
- **With a Serper key,** run one `/v2` search with a made-up `location` and see that it answers.
- **After an update of .NET,** run `tools/qa/table-end.js` against a running app.

## Outreach

**The new Outreach** (Maxi10022/outreach) has no call to Firecrawl. Its decision D-05 still leaves open how it will
search the web. Crawlstone is one answer, and has to be built in there.

**The old application** calls Firecrawl with a key from `WebResearch:ApiKey`. Nobody here could read its code. Look
there first:

```bash
git grep -n -i -E 'firecrawl|WebResearch|WebCredits|creditsUsed|api\.firecrawl'
```

| You find | It means |
|---|---|
| `PackageReference … firecrawl-sdk` | it can switch. All 30 releases, 1.0.0 to 1.17.0, were run against Crawlstone and work |
| `api.firecrawl.dev/v1`, or an `HttpClient` of its own | it can't switch by settings. Crawlstone has no `/v1` and answers 401 there, even with a good key |

### Switch

1. In Crawlstone issue a key named `Outreach`.
2. Give Outreach two settings. No code changes:

   ```bash
   FIRECRAWL_API_URL=https://crawlstone.example.com    # without /v2 at the end
   WebResearch__ApiKey=crawlstone_…
   ```

   The SDK reads the first by itself, unless the code passes an `apiUrl`. Then change it there.
3. Restart Outreach.

**Check:** let it search and read a page. In Crawlstone both stand in Request log with `Outreach` as the caller. The
same was run here with a small program on `firecrawl-sdk` 1.17.0.

### Go back

Remove `FIRECRAWL_API_URL`, put the Firecrawl key back into `WebResearch__ApiKey`, restart. Nothing else was changed,
and Crawlstone keeps nothing that Outreach needs. Keep the Firecrawl account until you no longer want to go back.

### What will differ

- **A search with a country is searched in that country's language,** Austria in German. A country with several
  (CH, BE, CA) gets the one most sites use, with a warning the SDK hides.
- **Pages closed by robots.txt fail** with 403, LinkedIn among them.
- **Budgets last longer.** Crawlstone counts 1 credit where Firecrawl counts 2 for a search or one per page of a PDF.
  Look at `ChatRun:WebCreditsPerRun` (300).
- **A slow page is asked for four times.** The SDK repeats a timeout by itself. With 60 seconds that takes some four
  minutes.
- **Errors have Crawlstone's own codes**, such as `DNS_FAILED` or `ROBOTS_DENIED`. The type stays `FirecrawlException`.

## What is yours to decide

Nothing here stops you: each has a default that works. The numbers are those of `ledger/owner-calls.md`; a dash stands
for one that is not in that list.

### Decide before the first real use

| # | Question | Now | Another decision |
|---|---|---|---|
| 4 | The Authentik application and provider | not made; development uses a fake admin | step 1 |
| 5 | Deploying, and the Data Protection certificate | agents never deploy; you make the certificate | steps 2 to 6 |
| 3 | A model endpoint, key and name | none. `json` and `summary` don't work | step 9 |
| 1 | Proxies of proxy-cheap.com | none. Sites that refuse Crawlstone stay closed | step 8 |
| 2 | A key of Brave or Serper | none, SearXNG alone | step 7 |
| 6 | Which `firecrawl-sdk` does Outreach use? | unknown; all releases work | nothing to change |
| 7 | Does robots.txt count for single pages, for Outreach too? | yes, as your brief says | Settings, Fetching, **Respect robots.txt** off, for all callers; or a second instance for Outreach |
| 29 | Must Chrome have its sandbox? | no: where the server refuses one, it runs without and warns | `Crawlstone__Browser__Sandbox=on`: such pages fail instead. Advised |
| — | How old may a page be? | 48 hours when the request doesn't say, kept for 7 days, shared by all keys | Settings, Cache |
| — | Who loses access when? | someone taken out of `crawlstone-admins` keeps it until the session ends, 12 hours at most | code: a shorter session, or asking Authentik in between |
| 15 | May a search that scrapes send `Authorization` or `Cookie` along? | no, 400. They would go to every site found. Other headers do go out, an `X-Api-Key` too | code |

### Worth a thought

| # | Question | Now | Another decision |
|---|---|---|---|
| 18 | The SDK repeats a timeout (408) four times | 408, as Firecrawl | code: another status for `/v2` |
| — | Typeshift, which your brief names | not used. Its answers have a shape fixed in code, while a caller of `json` brings its own. Crawlstone asks the model through Microsoft.Extensions.AI | an Agent would bring it in |
| 23 | Consent pages come back as the page | nothing is clicked; the page comes with a warning and is cached with it | code: Crawlstone declines or accepts by itself |
| 24 | A model that fails on every page of a job | the job still ends as completed, with warnings | code; the wait for a call is Settings, LLM, **Timeout** |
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
| 36 | Credits count lower than Firecrawl's (search 1 instead of 2 per 10 hits, a PDF 1 instead of 1 per page), so Outreach's budget of 300 lets more through | left so | lower `WebCreditsPerRun`, or code |
| 37 | Signing out of Crawlstone signs you in again at once with Authentik's default flow | step 1 names the flow that ends the session | choose the flow in Authentik |
| 40 | Some firewalls (ris.bka.gv.at, destatis.de) refuse Crawlstone its robots.txt but would let Chrome read it | Chrome doesn't ask, that could count as going around a block; the page is refused and says so | code: Chrome may ask |
| 48 | Webhook events while no signing secret is set | wait twelve hours, then are given up | set the secret |
| 49 | What the main content leaves out | comments, newsletter boxes, consent texts, cards that are mostly links | `mainOnly` false per request, or code |
| 51 | Calls to the model: 16 pages at once, half for jobs | as built; the wait counts into a page's duration, and a call cut off by a stop loses a page whose actions ran | `Llm:ConcurrentPages` |
| 53 | Actions after a page went to another site by its own code (a sign-in SDK, an identity provider) | not run, with the reason | request the login's address, or a `script` action |
| 54 | Typing into a frame of another site (payment, login) | refused | request the frame's address |
| 56 | What an error thrown by a `script` action said | told by kind and line, not by its words | return the words from the script |
| 59 | A page still loading after half of the time, four fifths where an element or an action is awaited | comes back unfinished, with a warning | a longer `timeoutMs` |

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
| 31 | An update of the tables waits for an old Crawlstone that still runs | without a limit | code; compose stops the old one first |
| 32 | Revoking a key that somebody has just rotated | takes a second click | code |
| 33 | A page of one sentence with a script takes 5 seconds | it waits for more text | Settings, Browser, **Longest wait for quiet** |
| 34 | Look-alike domains in search hits are shown in readable letters | yes | code: show the raw name |
| 38 | A proxy whose test can't tell, because the test page is down | is owed no further test | code |
| 39 | A proxy changed by someone else while you type its new password | the password stays with the address it was typed for | code |
| 41 | An SDK search with a country of several languages (CH, BE, CA) | the language most sites use, with a warning the SDK hides | code |
| 42 | The Data Protection certificate is missing at a start | Crawlstone doesn't start and names it | `Crawlstone__DataProtection__LostCertificates` gives it up |
| 43 | A playground run when Crawlstone stops | ends with its tab, also when its actions may have sent a form | code |
| 44 | A dashboard tab after a restart | reloads itself; unsaved fields outside a dialog are lost | code |
| 45 | Pages of a `/v2` batch or crawl | in the order completed, not that of the addresses sent | match them by `metadata.sourceURL` |
| 46 | A page with a heading or a link beside "Loading..." | reads as finished | code |
| 47 | A finished page with a menu and one sentence | waits 5 s, has a warning, is not cached | lower `MaxSettleMs` |
| 50 | The test suite takes 10 to 17 minutes, the plan asks for 5 | accepted | a machine with more cores |
| 52 | A finished page that ships ten times its text as data goes to Chrome each time | accepted, some 3 s each | code |
| 55 | Callers' logins sent through an `https` proxy before 2026-12-23 were readable at that proxy; fixed | nothing, no Crawlstone was deployed | if one ran so: change those logins, delete the cached pages and robots entries |
| 57 | A page that floods Chrome (5,000 requests, 10 million characters) | ended with a 422 | code: a warning |
| 58 | A page whose answer breaks off halfway | an error (502), as over HTTP | code |
| 60 | A dashboard tab whose line was away for minutes | is loaded anew; with typed text in a dialog it waits for a reload | code |
| 61 | With two instances, a key changed on one shows on the other's open page only at its next request | left so, one instance is planned | code |
| 62 | A page whose tab ends because the memory ran out | fails with a clear error and is not tried again; ask for it again, or give the container more memory | code |
| — | Proxy lines whose login could be an address | refused at the import | write them as `http://user:password@host:port` |
| — | Callers without a key | have no limit, each wrong key costs a query | Traefik's rate limit |
| — | Wikipedia in SearXNG | left out, since it wants a contact address | `deploy/searxng/settings.yml` |

## What nobody could test without you

| What | How far it got | Who finds out how |
|---|---|---|
| Your Authentik | the whole sign-in, "No access" and the sign-out with an Authentik 2026.8.7 of our own | step 6 |
| Dokploy | the same compose file behind a Traefik 3.6 | steps 3 to 5 |
| Ubuntu's AppArmor, which can refuse Chrome its sandbox | the sandbox works in the rehearsal's container | step 6, `Healthy` or `Degraded` |
| A bought proxy, and a site that refuses Crawlstone, opened through it | proxies in containers of our own, over http and SOCKS5. Those over https have no test yet | step 8 |
| A real language model | stand-ins | step 9 |
| Brave and Serper with a key | recorded answers; Brave refused a made-up key as it should. Serper was never asked at all | step 7 |
| Outreach itself | 30 SDK releases with a program that calls as it might | the switch above |
| A webhook to a receiver on the internet with a trusted certificate | receivers of our own | the first job with one |
| Chrome's memory in the built image, one process per origin | in 4 GB, 4 pages of 20 heavy frames at once (3.8 GB); a page of 100 such frames never fits (`docs/operations.md`) | watch the memory in the first weeks, owner call 62 |
| Weeks of running, and more load | 300 scrapes at once: 216 answered, 84 were told to wait (429). No test over many hours | watch the memory in the first weeks |
| Browsers other than Chrome, screen readers | keyboard and an automatic check (axe) | you, now and then |

## The definition of done

The nine points of [00-cto-plan.md](00-cto-plan.md) §13.

| # | Point | State | Evidence |
|---|---|---|---|
| 1 | Everything of the brief's §2 works through both APIs | done | built; scrape, search, crawl, map, screenshot and summary ran in the rehearsal; fixes since are in `ledger/reports/`; once more in `ledger/reports/S29.md` |
| 2 | The contract tests pass with `firecrawl-sdk` 1.0.0 and the latest | done | 41 of 41 on 1.0.0 in `src/Crawlstone.Tests.SdkFloor`; the same tests on 1.17.0 in the suite. All 30 releases by hand: `ledger/reports/S29B-2.md` |
| 3 | Build and format clean, two green suites on one commit, one of them with the network cut | done | 2026-12-23, on the code of the last commit: twice 7,605 tests, 0 failed, 21 skipped (the live tests, green in `ledger/reports/S29.md`); `ledger/decisions.md`, "The gate of S28" |
| 4 | Every page passed the UX check | done | screenshots and verdicts in `docs/qa/`, the last in `docs/qa/F34/review.md` |
| 5 | The security tests pass | done | `src/Crawlstone.Tests/Security/`, `ledger/reports/S28A.md` |
| 6 | `docker compose up` in a clean checkout serves the dashboard, scrapes a page with a script and searches | done | the rehearsal, and once more by the guide alone: `ledger/reports/S29B-3.md`, `ledger/reports/S30A-2.md`; memory in `ledger/reports/S29.md` |
| 7 | The live test ran against real sites | done | 126 addresses: `docs/qa/live/S29A-sites.md`; 68 more: `docs/qa/live/S29B-sites.md`; 20 more: `docs/qa/live/S29-sites.md` |
| 8 | Every finding is fixed or ruled on, every owner call is listed | done | `ledger/decisions.md`; low ones left as they are in `docs/plan/99-roadmap.md`, "Known limits"; owner calls above and in `ledger/owner-calls.md` |
| 9 | This handover with the steps to production and to Outreach | done | this file |
