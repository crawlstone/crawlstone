---
description: See how Crawlstone is doing, find out why a request failed, and look up who changed what.
---

# Activity and logs

Three pages tell you what happened. **Activity** shows the last 24 hours at a glance, the **Request log** has every
request, and the **Audit log** has every change that people made.

## Activity

This is the start page. One sentence sums up the day: how many requests came in, how many failed and how long they
usually took. Below are a chart by hour and the latest requests. Beside them you can start a scrape, a search or a
crawl, follow the running jobs, and see the failures grouped by reason and host. Select a reason to see those requests
in the log.

A red notice at the top means that a part is down:

| Notice | What it means |
|---|---|
| All proxies are unavailable. | Every enabled proxy is resting after failures. See [Proxies](proxies.md#states). |
| Search is unavailable. | The last three searches found no provider that answered. See [Troubleshooting](../operations.md#troubleshooting). |

## The request log

Every scrape, search, map, parsed file and job page is here, whether it came from the API or the Playground. You can
filter by time, type, result, API key and whole host name, or type how the address begins.

A crawl or a batch says **Started**: its job was taken on. How that went is on the job's own page, and each of its pages
has a row here.

Select a request to see what happened:

- **Attempts** lists each way Crawlstone tried to get the page, first directly, then in the browser or through a proxy,
  and why it moved on.
- **Proxy traffic** says how much data went to and from your proxies for the request, about as your provider counts it.
- **Warnings** tell you about a result that may not be complete.
- **Options** shows the request as JSON.
- **Open in playground** takes the address or the search there, so you can try it with other options.

Requests are kept for 30 days, see [What is kept](../configuration.md#what-is-kept).

## The audit log

The audit log says who changed an API key, a proxy or a setting, and who started or cancelled a job. Open **What
changed** to see the values before and after. For a secret it only says that it changed.

Sign-ins and password changes aren't in this log.
