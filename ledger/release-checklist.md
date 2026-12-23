# Release checklist

Filled by the orchestrator from every slice's report: new settings, tables, routes, packages, steps. S30 turns it into
the order an operator follows.

## Settings to provide
Connection string, Authentik authority, client id and secret, Data Protection certificate, known networks of Traefik
(`docs/bootstrap.md`, Settings).

## Per slice

- **S01:** table `crawlstone_blobs`; route `/files/{token}` (anonymous, by capability); 12 packages, all MIT or
  Apache-2.0.
- **S02:** events `SettingChanged`, `SettingReset`; tables of `SettingOverrides` and `AuditEntry`; Postgres channel `crawlstone_settings`,
  one connection per instance held for `LISTEN` (a pooler in transaction mode breaks it); `settings` check in `/health/ready`.
- **S04:** tables of `ApiKey`, `ApiKeyUsage`; settings `Limits:*`; `GET /api/v1/me`; limits count per instance.
- **S03:** table of `RobotsEntry`; settings `Crawlstone:Fetching:*`, `Crawlstone:Egress:SystemProxy`.
- **S07:** table of `HostProfile`; settings `Browser:*`; behind a NAT enter the server's public address in `Fetching:RefusedAddresses`.
- **S05:** settings `Content:MaxDocumentPages`, `Content:MaxMarkdownMegabytes`.
- **S06:** `POST /api/v1/scrape`, `GET /openapi/v1.json` (key); tables of `RequestRecord`, `CachedPage`; settings `Cache:*`.
- **S08:** `/v2/scrape`, `/v2/concurrency-check`, `/v2/team/*`; Outreach changes the base URL and the key only.
- **S10:** tables of `ProxyEndpoint`, `ProxyHealth`, `ProxyHostRest`; settings `Proxies:*`; the server must reach `Proxies:TestUrl`.
- **S12:** setting `Content:ParallelDocuments`; documents are read by a child process of up to 1 GB, so plan at least 4 GB; no single-file build.
- **S14:** `POST /api/v1/search`; settings `Search:*` (`SearXng:BaseUrl` must name the SearXNG service); keys of Brave and Serper optional.
- **S16, F8:** `POST /api/v1/batches`, `GET /api/v1/jobs`, `GET` and `DELETE /api/v1/jobs/{id}`, `GET /api/v1/jobs/{id}/pages`; tables of `Job`, `JobProgress`, `JobPage`,
  `JobStartFingerprint`; settings `Jobs:Workers`, `DefaultConcurrency`, `MaxConcurrency`, `RetentionHours`; durable queue `job-pages-waiting`.
- **S17:** `POST /api/v1/crawls`; setting `Jobs:MaxPagesPerCrawl`.
- **S11:** screenshots and PDFs under `/files` without a key until they expire; setting `Browser:ActionTimeoutSeconds`.
- **S21, F10:** pages `/` and `/request-log`; six indexes on the request log, built at start. Demo data exists in Development only.
- **S19:** tables of `WebhookDelivery`, `WebhookLane`; settings `Webhooks:SigningSecret` (made at the first start) and `Webhooks:AllowHttp`; the server must reach
  the receivers.
- **S15:** `POST /v2/search`; an unknown path under `/api` answers a problem with 404 for every method.
- **S18:** `POST /api/v1/map`; index `mt_doc_cachedpage_idx_host`, built at start.
- **S22:** page `/api-keys`. No setting, table or package.
- **S26:** page `/proxies`. No setting, table or package.
- **F13:** nothing to do; crawls run actions on the named site alone.
- **S13:** field `Tokens` of `RequestRecord`; settings `Llm:*` (`BaseUrl`, `ApiKey`, `Model`, limits, `Temperature`, `StructuredOutput`).
- **S20:** `/v2/crawl`, `/v2/batch/scrape`, `/v2/map` with their status routes; set `Crawlstone__PublicUrl` to the public address, or webhooks carry paths instead of links.
- **S24:** page `/playground`; package Markdig 1.8.0 (BSD-2-Clause). **F17, S28A:** nothing to do.
- **S27A:** `CRAWLSTONE_MEMORY`, `CRAWLSTONE_COMMAND_TIMEOUT`; at least 4 GB for Crawlstone, 8 GB for the server; `docs/operations.md` leads through the deployment.
- **S23:** pages `/settings`, `/settings/{section}`, `/audit-log`. No setting, table or package.
- **S25:** pages `/jobs`, `/jobs/{id}`; index on `WebhookDelivery (JobId, Number)`, built at start.
- **S27B:** settings `Shutdown:GracePeriod`; the sweep deletes what has ended; error code `unavailable` (503) while Crawlstone stops.
- **S28B:** the package SmartReader is gone. **F14, F16, F19, S28C-3:** nothing to do.
- **S28C-2:** an upgrade builds its indexes at the start without a time limit; stop the old Crawlstone first (`docs/operations.md`).
- **S28C-4:** an index on the health of proxies, built at start. **S30A:** `docs/plan/HANDOVER.md` leads through the way to production.
- **F20:** nothing to do.
- **F23:** `CRAWLSTONE_STOP_SECONDS` (Docker's limit for a stop, longer than `Crawlstone__Shutdown__GracePeriod`), `Crawlstone__DataProtection__LostCertificates`; wrong
  bootstrap settings stop the start; a replaced certificate is needed for one more start ("New certificate" in `docs/operations.md`).
- **F15-1:** nothing to do; pages cached before keep their old verdict until they expire.
- **F26:** nothing to do.
- **S28E-2:** index on `JobPage (JobId, Place)`, built at start. **F24:** nothing to do.
- **F25, F22-1:** nothing to do.
- **F21:** nothing to do.
- **S28E-3:** setting `Llm:ConcurrentPages` (16); the packages NJsonSchema, Newtonsoft.Json and Namotion.Reflection are gone. **S28C:** nothing to do.
- **F22, F27, F15-2:** nothing to do.
- **F18, S28E-4:** nothing to do. A Crawlstone that ran before 2026-12-23 with an `https` proxy: owner call 55, and delete `RobotsEntry` and the cached pages once.
- **F15:** nothing to do.
- **S28E:** files in `<temp>/crawlstone-nodes`. With a Serper key: one search with an unknown `location`, whether Serper refuses it or ignores it.
- **F28 to F34, S28 to S30:** nothing to do. More memory for the container helps pages full of frames (owner call 62).
- **S28D:** nothing to do. After an update of .NET run `tools/qa/table-end.js`.
