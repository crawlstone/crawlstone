# Traps: jobs, crawls, webhooks

A crawl's addresses and sitemaps have their traps in `../Mapping/CLAUDE.md`.

- An endpoint a client polls carries `[StatusRequest]`, or it uses up the key's own limit.
- Change a job's pages, counts or end only through a `JobChange`, under the job's lock. A query in between doesn't see
  what it added; `FindPendingAsync` does.
- `Place` of a completed page comes from `JobChange.Move` alone. `state=completed` and the facade's `skip` count by it.
- A test patches a `Job` only after it has ended: the end writes the document anew.

## Waiting

- Wait before `PageRunner` starts the scrape, never inside it: that uses up the page's timeout and a worker.
- Ask a site only through `Visits`: first the turn at a slow host, then a worker. Whoever holds a worker while waiting
  for a turn stops every job.
- Long waits, the model's too, belong in the queue `job-pages-waiting`, never in `job-pages`.
- `ModelRoom` bounds pages waiting for the model. Give back the turn at a slow host first (`TryEnterFromSlowHost`), and
  after `LeaveSiteAsync` use the caller's token, not the scrape's `Deadline`.

## Trying again

- A page's actions run once. Whatever tries a page again asks `MayHaveActed` or `PageOutcome.IsLast` first.
- A page with `Starts` was running when Crawlstone ended. It runs alone, in case it is what ended it.
- `PageFinisher` keeps a job's files for as long as its results. The sweep deletes them by `JobPage.Files`.

## Webhooks

- Events are `WebhookDelivery` rows saved with the `JobChange`, never messages. One instance delivers a job's lane,
  outside any transaction.
- Only the receiver's silence or a missing signing secret makes a lane rest. Any other failure must not, or one bad
  event holds up the rest.
- Take `WebhookLane.LockOf`, after the job's lock, before you write or delete a lane or its deliveries.
- A webhook's address can be a password. It stays in the encrypted request: never in a row, log, span or error.
