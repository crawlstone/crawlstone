# S21 UX QA: Activity and request log

Result: **BLOCK**. Checked on `d4b4dfe`, slot 2 (ports 5120 and 5122), Chrome, demo data (`--seed-demo`, about 100,000
records in `flint_s2`). Empty, loading, long content, outage and error states ran on a throwaway database.

## Checklist

| Item | Result |
|---|---|
| 1. Screenshots 1440 and 1024, light and dark | Taken. 390 and 768 as extras (ui-rules does not ask phone width here) |
| 2. States | Fail: long content, loading on a full load, clipped cells. Empty, filtered to nothing, populated, many items, error with retry, search outage pass. Not checked: no permission, proxy outage |
| 3. Keyboard | Pass for tab order, arrows, Enter, Escape, menu, focus return, palette. The log's arrow keys are not in the `?` sheet |
| 4. axe-core 4.10.3 | Pass: 0 violations of any impact, pages, sheet, menu, palette and every state |
| 5. Content rules | Pass |
| 6. References | Partial: `references.md` is from memory, no page opened, no side-by-side notes |
| 7. Tokens | Pass for colors and spacing. `height: 70vh` in `RequestLogPage.razor.css` |
| Slow line (75 ms each way) | Fail: the filters lose letters |

## Blocking findings

1. **Request log, Host and URL filters lose typed letters.** At one key every 320 to 400 ms, "status.example" ends as
   "sau.xml" or "sau.xmpl". 40 to 200 ms and 500 ms keep it. The navigation after the 300 ms pause reaches
   `OnParametersSet`, which overwrites `_hostText` with the older query value. Set the field from the query only when
   the query changed by something other than this typing.
2. **Request log, the Result filter is blank** after any failure link of Activity (`outcome=failed`). The filter
   applies, the select matches `Failed` only. Pass the parsed name to the select, for `kind` too
   (`request-log-filtered-*`).
3. **Request sheet, long content.** The title is the whole target and is not limited. A 2,000 character URL pushes
   every fact out of view. Clamp the title and show the full target in the body (`request-log-long-sheet-*`).
4. **Request log, clipped cells.** At 1440 "Cache" reads "Not cac…" and "From ca…", "Fetched" and "Caller" are cut too,
   with no title. At 768 times read "8 mi…" and results "Succeede" (`request-log-populated-768-light`).
5. **Full page load of Activity shows data, then the skeleton, then data.** Prerendering is on in `App.razor` (from
   bootstrap, against plan §1). The first response also waits for the queries, so the skeleton appears only on in-app
   navigation. Turn prerendering off for the routes.

## Notes

- A "No host" failure group links without a host filter, so the log shows that reason for every host.
- The reason filter is bare grey text ("Timed out") with no label and no way to remove it alone.
- "Retry" on Activity, "Try again" on the request log.
- The Activity skeleton is three faint lines that do not resemble the page.
- Sheet footer: "Open in playground" sits higher than the overflow button.
- "Copy request ID" gives no feedback.
- A running job links to `/jobs`, not to the job.
- At 390 px the table is unreadable.
- Demo data puts "The page was cut at its size limit." on a search.
- One 404 in the console on the pages. The resource was not identified.

Not rechecked: the "Show new requests" button, the reconnect banner.

## Screenshots

Names are `<page>-<state>-<width>-<theme>.png`.

| Page | States (1440 and 1024, light and dark) |
|---|---|
| activity | populated (also 390), table (also 390), empty, loading, long (with the search outage), error |
| request-log | populated (also 390), sheet (also 390), filtered, filtered-empty (also 390), empty, loading, long, long-sheet, error |
| extras | `request-log-menu-1440-*`, `activity-populated-768-light`, `request-log-populated-768-light` |

The files without this pattern (`activity-1440-light.png`, `requests-*`, `sheet-*`) are the builder's.

Scripts: `tools/qa/s21.js`, `s21-states.js`, `s21-use.js`, `s21-recover.js`. `tools/qa/hover.js`: 34 ok, 0 fail.
