# S25 UX review: jobs list and job detail

Branch `slice/S25` at 8737157, app on 127.0.0.1:5120 (`crawlstone_s25b`, demo data; `crawlstone_s25c` for the empty list), Chrome,
2026-12-22. Verdict: **BLOCK**.

## Blocking

1. **Long titles run under the actions** (detail, 1024 and 390). The title is one unbreakable path, painted beneath "Run
   again" or "Cancel job" and past the page's edge, so the page scrolls sideways. Also the plain
   `private.example/members` at 390. Fix: let the page header's title shrink and break anywhere
   (`min-width: 0; overflow-wrap: anywhere`). `detail-long-1024-light`, `detail-long-390-light`,
   `detail-failed-390-light`.
2. **A browser error code on screen** (pages table and sheet, failed page): "Connection failed. The page of 127.0.0.1
   did not load (ERR_EMPTY_RESPONSE)". The text comes from `Features/Fetching/Browsing/NavigationFailures.cs`. Fix: say
   in words what happened and keep the code out of what pages show. `live-sheet-failed-1440-light`.
3. **End on a row of a 3,000 page job loses the keyboard.** The focused row is virtualized away, focus falls to the
   body, and Home, End and the arrows do nothing after that. With 100 pages, or with the table itself focused, the keys
   work. Fix (`DataTable`): move focus to the row at the new end, or to the table.

## Should fix

4. A crawl opened as it starts shows one row and "Show 39 new pages" for as long as it runs, although the reader has
   not scrolled or focused anything. The plan asks for the button when the list is scrolled. `live-untouched-1440-light`.
   The list likewise offers "Show 1 new job" at its top.
5. Focus falls to the body after: confirming "Cancel job", closing "The job has already ended" (also while it is still
   open), "Run again" (opening a job by a link focuses its title), "Try again" (list, detail, pages), "Clear filters",
   "Show 1 new job". Put it on the title, the table or the control that took the place.
6. At 390 px the deliveries show Event and State only: tries, last answer and next try can't be reached.
   `deliveries-390-light`.

## Notes

- The pages table is 630 px high from y 371 at 1440x900, so it ends 100 px below the window. After End from a row the
  last rows stay under the fold.
- At 1024 the list drops "Type" and "Started by". Rows named `127.0.0.1` then look alike.
- At 1440 "Problem" is cut after about 50 characters while "Address" is mostly empty. The full text is in `title` and
  in the sheet.
- "Disallowed by robots.txt. robots.txt of … does not allow this page." says the same twice. So does "Host name not
  found. The host name could not be found."
- In the sheet the problem sentence, and "What this page brought was deleted.", sit on the list of facts with no gap.
- Running job: the detail says "71 of 128 … done, 3 failed", the list "74 of 128", for the same job.
- A job deleted or expired in the database while open stays as it was until reload. Its sheet and dialogs then say
  "This page no longer exists." or "This job no longer exists.", but a running one keeps "Cancel job". Rows were deleted
  by SQL, which sends no live update, so the app's own expiry sweep was not observed.
- Under the "Running" filter a job that ends stays, shown as "Completed".
- axe: `landmark-unique` (moderate) on `.job-pages` and `.job-deliveries`.

## Checklist

| Item | Result |
|---|---|
| 1 Screenshots | 1440 and 1024 light and dark, 390 light for the detail, all viewed in sheets; 55 kept |
| 2 States | Empty, filtered-empty, loading (table locked), error with retry (table renamed), populated, long, 3,000 pages, expired, unknown and bad id: shown. Long content fails (1). No permission: **unchecked**, Development always signs in an admin |
| 3 Keyboard | Fails (3); focus (5). Order, row arrows, Enter, Escape, menu, sheet and dialog returns are right. Shortcut sheet: **unchecked** |
| 4 axe-core | 0 serious, 0 critical |
| 5 Content | Fails (2). No GUID or enum name seen; no URL, header value or secret of the webhook in the page's HTML |
| 6 References | `references.md` names three, no Firecrawl dashboard. Status in words, one action at the upper right and a sheet beside the list match them |
| 7 Tokens | No raw color or size in the slice's `.css`, apart from the breakpoints in `@media` |

## Verified working (75 ms delay each way)

- A running job: table head and columns did not move, no skeleton, the focused row of the list stayed.
- The cancel dialog follows the job ("14 pages won't be fetched", then 10), names the webhook's silence, turns into
  "The job has already ended" when it does. "24 hours" matches "Results are deleted in 1 d" after a cancel.
- A double click on "Cancel job" and on "Run again" acted once. A double click on a row opened one sheet.
- Failed, timed out, site-error and robots pages say why in words, apart from (2).
- The breadcrumb at 390 px shortens with an ellipsis and keeps "Jobs" clickable.

## Screenshots

`<page>-<state>-<width>-<theme>.png`; `live-*` are from jobs run during the review.

- `again-dialog`: 1440-dark 1440-light
- `cancel-dialog`: 1024-light 1440-dark 1440-light 390-light
- `deliveries`: 1024-light 390-light
- `detail-cancelled`: 1440-light
- `detail-error`: 1440-light
- `detail-expired`: 1440-light
- `detail-failed`: 1440-light 390-light
- `detail-failedpages`: 1440-light
- `detail-loading`: 1440-light
- `detail-long`: 1024-dark 1024-light 1440-light 390-light
- `detail-running`: 1024-dark 1440-dark 1440-light 390-light
- `detail-unknown`: 1440-light
- `detail-webhook`: 1024-light 1440-dark 1440-light
- `list-empty`: 1024-dark 1440-light
- `list-error`: 1440-light
- `list-filtered-empty`: 1024-light 1440-light
- `list-loading`: 1440-light
- `list-populated`: 1024-dark 1024-light 1440-dark 1440-light
- `live-cancelled`: 1440-light
- `live-deleted`: 1440-light
- `live-deliveries`: 1440-light
- `live-ended-dialog`: 1440-light
- `live-sheet-failed`: 1440-light
- `live-sheet-ok`: 1440-light 390-light
- `live-untouched`: 1440-light
- `overflow-menu`: 1440-light
- `pages-error`: 1440-light
- `pages-failed`: 390-light
- `pages-loading`: 1440-light
- `pages-skipped`: 1440-light
- `sheet-failed`: 1440-dark 1440-light
- `sheet-ok`: 1024-light 390-light

## Script

`tools/qa/s25.js <baseUrl> <outDir> shots` shoots the demo states with axe; `... use` repeats findings 1, 3 and 5.
The live-job, delete, loading and error checks were one-off scripts and are not kept.

## Second look

`slice/S25` at 300e9c9, same app and database, 2026-12-22. Verdict: **PASS** for the job list and job detail.

| Finding | Result |
|---|---|
| B1 long titles | Gone: jobs 54 and 57 at 1440, 1024, 390; no sideways scroll |
| B2 browser codes | Gone on list and detail (table, sheet, progress words). Still shown elsewhere, see 1 |
| B3 End on a row | Gone: focus goes to the table, Home and End work; list, job, request log |
| M4 new crawl pages | Gone: rows join by themselves; no jump at the top, scrolled halfway or with a row focused. A state filter offers the button |
| M5 focus | Gone but for 2: cancel, ended dialog closed, run again, Try again (list, detail, pages), Clear filters, Show new, sheet closed |
| M6 deliveries at 390 | Gone: tries, last answer and next try stand under the event |

Also checked: the focus keeper leaves a filter, the palette, a menu and a click outside `main` alone; API keys (issue,
menu, revoke), proxies (add, remove) and a settings value keep focus on the page; `/settings/proxies` names its section
in the breadcrumb; counts of list and detail agree once a job has ended. axe-core: 0 violations of any impact on the
demo states of `tools/qa/s25.js` at 1440 and 1024, light and dark, at 390 light, and at 390 dark for the list, long,
failed-pages and webhook states. `s25.js`, `focus.js` and `jobs-live.js` all pass. The live checks ran with 75 ms added
each way. Dark and 1024 screenshots were looked at: nothing clipped, misaligned or faint.

Remaining, none blocking:

1. A browser code is still shown by the request log's detail and by the playground: "The page of 127.0.0.1 did not load
   (ERR_EMPTY_RESPONSE)" (`requestlog-code-1440-light`). Neither page is part of this slice. Fix: keep the code out
   where `NavigationFailures` words the message, or strip it on those two pages too.
2. "The job has already ended" opens with focus on the body: Enter does nothing until Tab has reached "Close". Escape
   works, and after closing focus is on "Run again".
3. In the sheet "What this page brought was deleted." still has no gap above it.
4. `/settings` itself shows the first section with "Settings" alone as breadcrumb.
5. While a crawl ran, the list read one page more than the detail in three samples; likely refresh timing, not confirmed.

Not looked at again: no-permission state, shortcut sheet, the expiry sweep, the loading, empty and error screenshots,
and the first look's notes on doubled robots.txt and DNS sentences and on ended jobs under the "Running" filter.
