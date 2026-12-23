# S21 UX QA: Activity and request log

## Second review, at `f4dc364`: BLOCK (one finding)

Slot 2 (port 5120, database `crawlstone_s2`, demo data), Chrome, 75 ms added each way for typing and menus.

### The first review's findings

| Finding | State | Seen |
|---|---|---|
| UX21-1 filters lose letters | Closed | host and URL text kept at 60 to 500 ms a key; clear and leave while a pause is pending stay cleared. Only two programmatic changes with no time between them bring the first value back |
| UX21-2 blank result filter | Closed | `failed`, `FAILED`, `fAiLeD`, `kind=SEARCH`, the Activity failure link |
| UX21-3 long sheet title | Closed | two lines, whole address in the body |
| UX21-4 clipped cells | Closed | at 1440, 1024, 768 only the address is cut, with a title and the sheet |
| UX21-5 prerendering | Closed | skeleton then data; chosen dark theme is in the served HTML, no light frame; reconnect banner and recovery; not-found, no-access, sign-in failed, `/dev/ui` |
| UX21-6 notes | Closed | No host filter and chip, Reason chip, Try again recovers, visible skeleton, footer aligned, "Request ID copied", no "page was cut" on searches, no 404 on page loads |

### Blocking

1. **Request log, "Show N new requests" counts one too many.** Open `/request-log?outcome=succeeded`, send one scrape
   that fails: the button says "Show 1 new request" and showing it adds nothing. Unfiltered, one request has shown as
   "2". The newest row's time has 100 ns digits, the database compares microseconds, so `RequestLogReader.CountSinceAsync`
   (`At > since`) can count the row already shown. Fix: leave the newest shown row out of the count by its id (or
   compare at the stored precision), with a test whose time has a seventh digit of 5 or more.

### Notes

- The new-requests button takes its own line, so the table and the rows being read move down by about 44 px when it
  appears (plan §3: new rows do not move what the reader looks at). Overlaying it or reserving the line would fix it.
- At 1440 the address column is cut while "Fetched" has room to spare.
- The "Request ID copied" toast covers the sheet's footer buttons while it shows.
- `height: 70vh` in `RequestLogPage.razor.css` is still a raw size.
- From the first review: a running job links to `/jobs` (S25); the references are from memory.

### Checklist

| Item | Result |
|---|---|
| 1. Screenshots | Changed pages retaken |
| 2. States | Proxy outage (new), loading, error with retry, long content pass. Live update fails (above). Empty and filtered-empty not retaken. No permission: the page seen at `/access-denied`; a real non-member sign-in not checked (no Authentik) |
| 3. Keyboard | Pass: tab order, arrows, Enter, Escape, menu, focus return, palette |
| 4. axe-core | Pass, 0 violations on the pages, sheet, new-requests button, proxy notice, loading |
| 5. Content rules | Pass |
| 6. References | As in the first review (partial) |
| 7. Tokens | Not rechecked beyond the `70vh` above |

New screenshots: `activity-proxy-down-*`, `request-log-new-1440-light`, `request-log-reconnect-1440-dark`,
`request-log-populated-768-dark`. `*-long-sheet-*` show a 2,000 character address.

## First review, at `d4b4dfe`: BLOCK

Its findings are UX21-1 to UX21-6 in `ledger/decisions.md`; the full text is in this file at commit `c5432ba`.
Scripts: `tools/qa/s21.js`, `s21-states.js`, `s21-use.js`, `s21-recover.js`.
