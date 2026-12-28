# Backlog

What isn't built, isn't decided or doesn't work well. Delete a line once it is settled.

## Before going live

- **The first version tag.** `deploy/install.sh` can't work before. In the commit it names, lead the README and
  [Self-hosting](self-hosting.md) with the install command, and give [Operations](operations.md#upgrades) the upgrade
  without a checkout. After it, make the package public once in GitHub's package settings.
- **The image must not be published with Chrome for Testing.** Google's
  [terms](https://policies.google.com/terms) forbid to distribute it. Chromium may be; Chrome's headless shell may too,
  but fails the tests that keep a login from other sites' frames.
- **License texts of the NuGet packages** aren't in the image yet, only their list.
- **A Dokploy template.** It holds a compose file without a folder beside it, so the seccomp profile and SearXNG's
  settings need another way in.
- **Optional:** proxies (without them, sites that refuse Crawlstone stay closed), a language model (for `json` and
  `summary`), a key for Brave or Serper (SearXNG's engines block some servers).
- **Never tried with the real thing:** Dokploy, a bought proxy, a language model, Brave and Serper with a key, a public
  webhook receiver, weeks of load, screen readers.

## Defaults you may want to change

| Now | Change it by |
|---|---|
| robots.txt counts for every caller | `FETCH_RESPECT_ROBOTS` |
| New proxies are tested against `api.ipify.org`, which sees their addresses | `PROXIES_TEST_URL` |
| Webhooks may go to plain http | `WEBHOOKS_ALLOW_HTTP` |
| 16 pages at once ask the language model | `LLM_CONCURRENT_PAGES` |
| Jobs and their events are never deleted, only their pages | code |
| A model that fails on every page still leaves the job completed | code |
| A map lists pages other keys scraped, without their queries | code, if your callers don't trust each other |
| Some firewalls let Chrome read robots.txt but not Crawlstone; such pages are refused | code |
| Webhook senders are shared per job, so one key with hundreds of jobs can delay others | code |
| Keys have no end date in the dashboard, proxies are removed one by one | code |
| Requests without a valid key have no rate limit | Traefik |

## Known limits

**Fetch**
- A page whose Chrome tab runs out of memory fails and isn't tried again. In 4 GB, four pages of 20 heavy frames fit.
- A finished page of one short sentence waits 5 s, since only its words tell it from "Loading".
- A `defer` script that never arrives holds a page for half of its time.
- Digest passwords of proxies don't work on plain-http pages. A plain-http proxy that passes every header on can leak
  its own password to plain-http sites; buy SOCKS5.

**Content**
- Slider headlines in `li > a > figure` can be lost. PDF tables without lines stay text. Scanned PDFs aren't read.
- Consent pages of golem.de and derstandard.at come back as the page.

**Jobs and search**
- A crawl's page counts the pages read without actions, but doesn't list them.
- After a freeze of 100 s, pages can be fetched twice.
- A country with several languages is searched in one of them. A hit's `9/1/2025` is read as September 1st.

**Dashboard**
- Over a slow line the first letters typed into a refused field of the settings form can get lost: its fields aren't bound
  with `@bind-Value`, which `FormValueControlBase` needs to tell old parameters from new ones.
- A tab that is open when its session ends works on until it is reloaded. A restart of Crawlstone ends them all.
- Sign-ins and changes of an account aren't in the audit log.
- A stored API key of the language model goes only with the whole section, back to the configuration.
- Enabling, disabling or removing a proxy doesn't notice that somebody else changed it.

## Not built

| Feature | What is ready for it |
|---|---|
| Change monitors | jobs, schedules, webhooks; needs a page history and a diff |
| Agent | the services map onto Typeshift tools |
| Interactive browser sessions | the browser pool; needs long leases and a session store |
| Uploads (`/v2/parse`), Excel, PowerPoint | the document parsers take a stream |
| Text recognition for scanned PDFs | the parser reports pages without text |
| Proxy lists that follow the provider | the import reads such lists; needs a schedule, and to update and remove proxies per source |
| A second instance | jobs are durable; limits, cancelling and the live feed would have to leave the process |
| Several tenants, roles, credits | records carry the key; one place holds the policies |
