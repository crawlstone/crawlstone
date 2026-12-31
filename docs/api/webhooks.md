---
description: Let crawls and batches report to your app, and check that a webhook really comes from your Crawlstone.
---

# Webhooks

A crawl or batch can tell your app when something happens, so it doesn't have to ask. Add a `webhook` to the request
that starts the job:

```bash
curl https://crawlstone.example.com/api/v1/crawls \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{
    "url": "https://example.com/docs/",
    "webhook": {
      "url": "https://app.example.com/hooks/crawlstone",
      "events": ["completed", "failed"],
      "metadata": {"customer": "42"}
    }
  }'
```

| Field | Default | What it does |
|---|---|---|
| `url` | required | Where Crawlstone sends each event with `POST` |
| `events` | all | `started`, `page`, `completed` and `failed` |
| `headers` | | Headers to send along, such as an `Authorization` |
| `metadata` | | Values of your own, which come back in every event |

## What arrives

```json
{
  "id": "01a2be6a-0b1c-7d2e-8f30-415263748596",
  "type": "job.completed",
  "jobId": "01a2be69-9f54-7818-b097-abe8ee7ba7d1",
  "kind": "crawl",
  "job": { "status": "completed", "total": 12, "completed": 12, "failed": 0 },
  "metadata": { "customer": "42" },
  "createdAt": "2026-12-28T20:48:47Z"
}
```

`type` is `job.started`, `job.page`, `job.completed` or `job.failed`. A `job.page` has a `page` instead of a `job`, with
its address and state but without its content. [Get that](crawl.md#follow-a-job) from the job.

Answer with a 2xx status within 10 seconds. Otherwise Crawlstone tries again after 1, 5 and 15 minutes. The `id` stays
the same, so you can tell a repeated event from a new one.

- A job that is cancelled sends no end. If you cancel it, its waiting events are dropped too.
- After a failed try, `job.completed` can arrive before an earlier page's event.
- A job started through `/v2` sends Firecrawl's events instead, signed in `X-Firecrawl-Signature`. There, every end is
  `completed`, a cancelled job's too, as Firecrawl has no other event.

## Check the signature

Every event has the header `X-Crawlstone-Signature: sha256=<hex>`, the HMAC-SHA256 of the raw body with your signing
secret. Get the secret in the dashboard with [**Rotate secret**](../dashboard/settings.md#webhooks). A new one counts at
once.

```python
import hashlib, hmac

def is_from_crawlstone(body: bytes, header: str, secret: str) -> bool:
    expected = "sha256=" + hmac.new(secret.encode(), body, hashlib.sha256).hexdigest()
    return hmac.compare_digest(expected, header)
```

```js
import { createHmac, timingSafeEqual } from "node:crypto";

export function isFromCrawlstone(body, header, secret) {
  const expected = Buffer.from("sha256=" + createHmac("sha256", secret).update(body).digest("hex"));
  const actual = Buffer.from(header ?? "");
  return actual.length === expected.length && timingSafeEqual(actual, expected);
}
```

Compute it over the body exactly as it arrived, before anything parses it.

## A secret for each key

If several people receive webhooks from your Crawlstone, each of them could forge events to the others, since they all
know the secret. With [`WEBHOOKS_SECRET_PER_KEY=true`](../configuration.md#jobs-and-webhooks), a job that an API key
started is signed with that key's own secret: the HMAC-SHA256 of the key's id, keyed with the signing secret, both as
UTF-8 text, written as 64 lower-case hex digits. Use those digits as text, as you would the signing secret:

```bash
printf %s "$KEY_ID" | openssl dgst -sha256 -hmac "$SIGNING_SECRET"
```

- The id is in lower case with hyphens. The dashboard shows it as `key=` in the address of the Jobs page once you filter
  by that key.
- Give a receiver's owner the result, never the signing secret.
- Rotating an API key keeps its id and so its webhook secret. A new key gets a new one, and a new signing secret changes
  them all.
- A job started or run again in the dashboard has no key, so the signing secret itself signs its webhooks.

## Receivers in your own network

Crawlstone refuses private addresses. Allow the receiver's host with
[`FETCH_ALLOWED_PRIVATE_HOSTS_0`](../configuration.md#fetching-pages). To send webhooks only over https, set
`WEBHOOKS_ALLOW_HTTP=false`.
