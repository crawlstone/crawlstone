# F34, UX look: PASS

Chromium 1440 px, app on 5120 (`crawlstone_s2`), delay each way through a proxy. Only the three flows the slice changed,
a keyboard pass and axe on `/settings` and `/api-keys`. The rest of `docs/ui-rules.md`'s checklist is not checked.

## Flows (`tools/qa/f34.js` and probes of my own)

| Flow | 0 / 75 / 250 ms (4 tries each) | 400 ms |
|---|---|---|
| `?action=issue`, Escape or Cancel: heading; key issued: "Issue key" | all | all (2 tries) |
| Issue dialog opened by the palette, Escape | heading | dialog stays, L1 |
| Saved, then click or Tab to another field | kept | kept (2 tries) |
| Search under way, then Settings | `/settings/fetching`, marked | same |

Own probes at 0 and 400 ms, all kept the person's focus and letters: eight letters typed into a second field during a
save; Replace and Cancel of a secret followed by a click elsewhere; a secret saved, then click and type; Rotate
dialog closed by Escape (back on its button); search then Settings by the link and by `g s`; Escape before the
circuit was up.

## Keyboard and axe

- Tab: `/settings` 39 stops, `/settings/search` 38, `/settings/webhooks` 31, `/api-keys` 84. No trap, no stop without
  a ring or off screen, no control missed. Issue dialog and row menu open by Enter, Escape returns to the opener.
- axe: 4 pages and the issue dialog, light and dark, 10 runs, 0 violations of any impact. No page errors.

## Findings

No high or medium.

- **L1, low, not from this slice.** `/api-keys`, 400 and 600 ms, Issue dialog opened by Ctrl+K "Issue": the first
  Escape gets a `keydown` but no `cancel`, the dialog stays; the second closes it and the heading has the focus.
  A build of 414ccc42, without F34, does the same at 400 ms. Not a trap. 0 to 250 ms close at the first Escape.
- **L2, low, the builder's owner call.** A save still takes the focus back from a button of its own row. Read in
  `ledger/reports/F34.md`, not tried.

The probes left a fake Brave key in `crawlstone_s2`.

## Shots

`review-issue-dialog-1440-dark`, `review-api-keys-1440-light`, `review-settings-webhooks-1440-dark`,
`review-typing-during-save-1440-light` (400 ms), `review-search-then-settings-1440-light` (400 ms),
`review-palette-escape-400ms-1440-light` (L1). All `.png`, beside the builder's four.
