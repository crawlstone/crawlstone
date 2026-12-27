---
description: Issue a key for each app, limit it, rotate it without an outage, and revoke it.
---

# API keys

Every call to the API needs a key. Give each app its own: the logs then show who sent what, and you can stop one app
without touching the others.

## Issue a key

Select **Issue key** and name it after the app that uses it. **Requests per minute** is optional. Leave it empty for the
default of 300, which [`LIMITS_REQUESTS_PER_MINUTE`](../configuration.md#limits) changes for all such keys.

> [!WARNING]
> You see the key only once. Copy it before you close the dialog, since Crawlstone can't show it again.

The page has an example call in cURL and in C# that you can paste right away.

## Rotate a key

**Rotate key** gives a key a new value and keeps its name and limit. You choose when the old value stops: at once, or in
1 hour, 24 hours or 7 days. Pick a time that is long enough to update your app, and nothing fails in between.

Only one old value works at a time. If you rotate again before it stops, the oldest one stops at once.

## Change the limit or the name

Both are in the menu at the end of the row and apply right away. A caller that goes over its limit gets the status 429.

## Revoke a key

**Revoke key** refuses every request with that key from then on, and you can't undo it. Jobs it started keep running.
Without the key, you can only follow or cancel them on the [Jobs](jobs.md) page.
