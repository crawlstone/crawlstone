---
description: What the pages of the Crawlstone dashboard are for, and how to get around quickly.
---

# The dashboard

The dashboard shows what Crawlstone is doing and lets you try requests, hand out API keys and change the settings that
matter while it runs. Your apps do the actual work through the [API](../api.md), and everything they do shows up here.

## The pages

| Page | What you do there |
|---|---|
| [Activity](activity.md) | See whether everything is fine: requests, running jobs and failures of the last 24 hours |
| [Playground](playground.md) | Try a scrape or a search, and copy it as code |
| [Jobs](jobs.md) | Follow crawls and batch scrapes, cancel them or run them again |
| [Request log](activity.md#the-request-log) | Find out what happened to a single request |
| [API keys](api-keys.md) | Issue, limit, rotate and revoke keys |
| [Proxies](proxies.md) | Add proxies for sites that refuse your server |
| [Settings](settings.md) | Tune fetching, jobs and limits, connect a language model or a sign-in provider |
| [Audit log](activity.md#the-audit-log) | See who changed what |

Your [account](sign-in.md), with the password and two-factor sign-in, is behind the person icon at the top right.

## Getting around

Press `Ctrl` `K` to open the command palette, which jumps to any page and can issue a key or start a new scrape. `?`
lists all shortcuts, for example `G` then `J` for Jobs. If single keys get in your way, you can switch them off in that
list.

All lists but the audit log stay up to date without a reload. New rows never push away the one you are reading: a button such as **Show 12 new
requests** appears instead, and you decide when to load them.

Filters are part of the page's address. You can bookmark a filtered list, or send the link to someone else who can sign
in.

The sidebar groups the pages by what they are for: **Build** a call, **Monitor** what ran, **Manage** what Crawlstone
uses. The button at the left of the top bar folds it to its icons.

The icon beside the search field switches between the light theme, the dark theme and that of your system.
