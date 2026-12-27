---
description: Follow crawls and batch scrapes page by page, check their webhooks, cancel them or run them again.
---

# Jobs

A job is a crawl of a whole site or a batch of addresses. Start a crawl in the
[Playground](playground.md#crawl-a-site), or have your apps start jobs [through the API](../api.md). The dashboard shows
how far each one is, and lets you cancel it or run it again.

The list has the newest jobs first and filters by status, type and API key. A warning sign means that something needs a
look, and its text says what.

## One job

Select a job to open it. At the top you see who started it, what was asked for and how far it is. Below are its pages:

| State | Meaning |
|---|---|
| Waiting | Not fetched yet |
| Fetching | Being fetched right now |
| Done | Read, with its content ready |
| Failed | Couldn't be read. The column **Problem** says why |
| Skipped | Left out on purpose. The column **Problem** says why |
| Not fetched | The job ended before its turn, for example because you cancelled it |

Select a page to see what came back. To see only the failures, choose **Failed** from the list above the table.

## Webhook deliveries

If the job has a webhook, the page lists its events with their state, the number of tries and the receiver's last
answer. A receiver that doesn't answer with 2xx is tried again after 1, 5 and 15 minutes. After that the event is
**Given up**.

## Cancel or run again

**Cancel job** stops a running job. Pages that are already done stay readable, and no new ones are fetched.

**Run again** starts a new job with the same settings once the old one has ended. For a batch this works until its pages
are deleted. It also sends the same headers, runs
the same actions and calls the same webhook, so check that your receiver can handle that.

## How long results stay

Pages are deleted 24 hours after the job ends, unless you change
[`JOBS_RETENTION_HOURS`](../configuration.md#jobs-and-webhooks). The job itself stays in the list, marked **expired**,
with its counts.
