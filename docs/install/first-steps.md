---
description: Scrape your first page with a new Crawlstone, check that everything works, and make it ready for daily use.
---

# First steps

Crawlstone runs and you are signed in. This page gets you to the first scraped page, and then through what a server
needs before you depend on it.

## Scrape a page

1. Open **API keys**, select **Issue key** and copy the key. You see it only once.
2. Scrape a page with it:

```bash
export CRAWLSTONE_KEY=crawlstone_…

curl https://crawlstone.example.com/api/v1/scrape \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{"url": "https://example.com"}'
```

The answer has the page as `markdown`. [Scrape](../api/scrape.md) shows what else you can ask for.

## Check every part

| Part | How | It works when |
|---|---|---|
| Chrome | Take a screenshot in the [Playground](../dashboard/playground.md) | you see the picture |
| Chrome's sandbox | Ask `/health/ready` after that screenshot | it says `Healthy`. `Degraded` means Chrome runs [without it](../operations.md#chromes-sandbox) |
| Search | Search for something in the Playground | hits appear. If not, the search engines block your server, see [below](#connect-what-you-need) |
| Jobs | Start a crawl of a small site with a limit of 5 pages | it completes under [Jobs](../dashboard/jobs.md) |

## Connect what you need

Everything here is optional, and you do it in the dashboard under **Settings** or **Proxies**, without a restart.

| Connect | For |
|---|---|
| [A language model](../dashboard/settings.md#language-model) | the formats `json`, `summary`, `question` and `highlights` |
| [Proxies](../dashboard/proxies.md) | sites that refuse your server's address |
| A key for Brave, Serper or Litescrape, under **Settings**, **Search** | searches when SearXNG finds nothing. They are asked after it |
| [A sign-in provider](../dashboard/sign-in.md#connect-a-provider) | your team, through OpenID Connect |

## Before you depend on it

- **Change the admin's password** under **Account**, and turn on
  [two-factor sign-in](../dashboard/sign-in.md#two-factor-sign-in).
- **Keep a copy of `ENCRYPTION_KEY`** apart from the server. Without it nobody can read the stored secrets, not even with
  a backup of the database.
- **[Back up](../operations.md#backup-and-restore) the database every day**, and try a restore once.
- **Set `BROWSER_SANDBOX=on`** once `/health/ready` said `Healthy`, so that no server update can quietly take the
  sandbox away.
- **In a container or behind a NAT**, set `FETCH_REFUSED_ADDRESSES_0` to the server's public address, and
  `FETCH_REFUSED_ADDRESSES_1` to its IPv6 address if it has one. The installer adds those it finds to `.env`. After any
  other way of installing, add them by hand.
- **Monitor `/health/ready`** by its status code.
