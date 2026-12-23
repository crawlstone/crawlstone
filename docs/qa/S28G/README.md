# S28G: UX QA

Verdict: BLOCK. Chrome, slot 1, 75 to 400 ms added each way; scripts are `tools/qa/s28g-*.js`.

| Checklist item | Result |
|---|---|
| Screenshots 1440, 1024 and 390, light and dark | Taken for the changed states; not every state in all six |
| States | Changed states only. Fail: rotate dialog wording |
| Keyboard | Toast, rotate dialog and refused save pass. Fail: search and secret save over a slow line |
| axe-core | 0 violations on every state it ran on |
| Content rules | Fail: "There is no secret yet" |
| References | `references.md`, not compared again |
| Tokens | No CSS in the diff |

## Findings

1. Rotate dialog, secret not readable (all widths and themes): "There is no secret yet" stands beside "Must be entered
   again. The key that encrypted it is lost." Flint makes a secret at start, so "yet" is false (ui-rules §4).
2. `/settings` from the sidebar, then typing in the search at 75 ms: 1 to 5 letters of "timeout" stay and focus jumps
   to the heading. Also on the merge base.
3. Secret saved by Enter or Save at 75 ms and more: focus lands on the page container, not "Replace". Also on the
   merge base.
4. Notes: the toast is 54 Tab presses away on Jobs (1440); after another tab rotates the secret the row says
   "Changed just now by ...", not "changed it after you"; "Next try" stays as an empty column.

## Screenshots

`<name>-<width>-<theme>.png`: `key-failure-{rename,limit,revoke}`, `rotate-none`, `webhooks-none`, `deliveries-none`,
`setting-overtaken`, `setting-refused`, `settings-first`. The other files are the builder's.

## After the fixes (builder, not reviewed)

`rotate-none-*`, `rotate-without-secret-*` and `setting-overtaken-*` were taken again by `unreadable.js`, with axe
clean on each state it shot. The counts stand in `ledger/reports/S28G.md`; `step.js`, `secret-focus.js` and
`arrivals.js` take them.
