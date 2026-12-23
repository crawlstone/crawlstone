# F26 UX QA

**PASS.** No blocker by the checklist. Findings 1 to 4 are small to fix and worth fixing before the slice lands.

Reviewed: branch `slice/F26` at 54105b5, the running app on port 5120 with demo data.

## Findings

1. Proxies: a click anywhere on a row now opens the edit sheet (shared `row-arrows.js`), but the pointer stays an arrow.
   `ProxiesPage.razor.css` needs the `cursor: pointer` rule the other three tables got.
2. Proxies: a click on the padding of an open row menu opens the edit sheet (`proxies-menu-1440-light.png`). The click
   handler should ignore clicks inside `[role=menu]` / `[popover]`.
3. Request log, a job's pages, proxies: after a double click on a row (not on its name), closing the sheet puts the focus
   on the table, not the row. Also on localhost. `preventDefault` on a `mousedown` with `detail > 1` would likely do.
4. Activity: the 25th bar gets a time label (U9). It sticks out past the chart at 1024 and makes the page scroll
   sideways at 390 (`.chart-times`). 390 is not a required width for this page.
5. Activity: two "22:00" ticks and two "22:00" rows under "Show as a table". Nothing says the first and last are parts,
   so the short last bar reads as a drop.
6. Revoke dialog: "Jobs it started go on" also stands under "It has never been used." "keep running" reads better than
   "go on".
7. `tools/qa/rows.js`: passes, and fails when `row-arrows.js` is emptied. It clicks one point per row (not "anywhere"),
   does not cover proxies, the cursor, or the focus after a double click. Its Ctrl case passes an argument that
   `clickRow` ignores.
8. Request options: letters such as "ö" read right. An emoji still shows as `\uD83D\uDE00`.

Not from this slice, or minor: a middle click on a job row opens nothing (only the name is a link). A click on the
backdrop leaves the sheet open. A click that dismisses an open menu on another row also opens that row.

## Checklist

| Item | Result |
|---|---|
| Screenshots 1440 and 1024, light and dark | Pass. All four combinations loaded and checked; a selection is kept. |
| Phone width | Job detail and API keys (revoke dialog) pass. Activity scrolls sideways (finding 4). |
| 1366, 1280 | No sideways scroll on the pages of this slice. |
| States | Populated, filtered, narrowed to empty, sheet, dialog, long list pass. Loading, error, no permission: not checked. |
| Keyboard | Arrows and Enter on the rows, Escape returns focus, the running job link: pass. No trap seen. Finding 3. |
| 75 ms each way | Double click opens once, click then Enter once, host filter keeps its letters. |
| axe-core | 0 violations on the states of `tools/qa/f26.js`. |
| Content rules | Pass, notes 5 and 6. |
| References | No new pattern. A whole row as the target, as in Linear and Vercel logs. Not compared side by side. |
| Tokens | Pass. The changed CSS adds no raw color or spacing value. |

Row pointer: jobs, a job's pages, request log pass. Proxies lights and opens with an arrow pointer (finding 1). API keys
rows neither light nor open, which is honest. The audit log has no table rows.

Filters: the first one moves the table at none of 1440, 1366, 1280 and 1024.

## Screenshots

- `request-log-populated-1440-light`, `-filtered-1024-dark`, `-empty-1440-light`
- `request-sheet-options-1440-dark`
- `activity-populated-1440-light`, `-1024-dark`
- `api-keys-revoke-1440-light`, `-1024-dark`, `-390-light`
- `audit-log-proxy-1440-light`
- `jobs-hover-1440-light`, `job-pages-1024-dark`, `-390-light`
- `proxies-hover-1440-light`, `proxies-menu-1440-light`

The review added a SOCKS5 proxy and four keys named "QA F26" to the database `crawlstone_f26`.
