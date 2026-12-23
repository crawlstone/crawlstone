# Traps: jobs, crawls and webhooks

Addresses and sitemaps of a crawl stand in `../Mapping/CLAUDE.md`.

- An endpoint a client polls for a job carries `[StatusRequest]`, or it uses up the key's own limit.
- Every change of a job's pages, counts or end goes through a `JobChange`, under the job's lock. A page it added or
  moved is not in the database before it is saved, so a query in between doesn't see it: `FindPendingAsync` adds them
  itself.
- A page of a job waits (a delay, a slow host, a free worker) before `PageRunner` starts its scrape. A wait inside the
  scrape uses up the page's timeout and a worker of all jobs.
- Whatever a job asks a site for goes through `Visits`: the turn at a slow host first, one of the places for those
  (`SlowShare`, half of the workers), then a worker (`PageSlots`).
  Whoever waits for a turn with a worker in hand keeps every job waiting, and two turns in one hand wait for each other.
- What a job waits for long, a language model too, it waits for in the queue `job-pages-waiting`; `job-pages` has places for all jobs alone.
  Pages with `delayMs` share its 2,048 places with those of slow hosts: past that, they hold each other up.
- A page with `Starts` was under way when Crawlstone ended, and runs without others beside it, or they fail with the one
  that ends Crawlstone each time.
- A page's actions run once: `PageActions` marks the page before its scrape, and only a scrape that surely began none
  takes the mark away. Whatever tries a page again asks `MayHaveActed` or `PageOutcome.IsLast` first.
- The scraper keeps a page's files for `Retention:FileHours`. A job's live as long as its results: `PageFinisher` keeps
  them, the sweep deletes them by `JobPage.Files`.
- A webhook's events are rows (`WebhookDelivery`), told in `JobChange` and saved with it, never messages. One instance
  at a time delivers a job's lane (`WebhookLanes`), outside any transaction. A failure that is not the receiver's
  silence must not make the lane rest, or one bad event holds up the others. A missing signing secret does: it holds for
  all of them, uses up no try and ends after half a day.
- Whatever writes or deletes a job's lane or its deliveries takes `WebhookLane.LockOf`, after the job's lock: `Store`
  brings back what a delete in between took away. A cancel only marks the lane; whoever takes it next gives up the rest.
- In a test, patch a `Job` once it has ended: its end writes the document anew from what it loaded before.
- A webhook's address can be a password: it stands in the encrypted request alone, never in a row, a log, a span or an
  error. `JobSecrecyTests` looks.
- A completed page's `Place` comes from `JobChange.Move` alone, under the job's lock, and `state=completed` and the
  facade's `skip` count by it: a page completed any other way is in neither list. Other lists stand by `Ordinal`.
- `ModelRoom` bounds the pages of jobs in memory before the model. Never wait for it with the turn at a slow host in
  hand: `TryEnterFromSlowHost`, or give the turn back. What a page waits for the model counts against no timeout: after
  `LeaveSiteAsync` use the caller's token, never the scrape's `Deadline`.
