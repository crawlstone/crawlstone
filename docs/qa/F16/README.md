# F16 UX check: request log columns (L17), API key focus and limit (UX22-7, UX22-8, RS22-7)

Verdict: PASS (targeted check of the changed behaviour only; not a full checklist run).

| Item | Result |
|---|---|
| L17, 390 to 1600 px, header/cell alignment, no sideways scroll | pass |
| Filtered-empty, loading, error at 1366 (measured; error shot looked at) | pass |
| UX22-7 focus after "Try again" (keyboard, mouse; failed and helped) | pass |
| UX22-8 focus after Rename / Change limit on a revoked key (Escape, Cancel) | pass |
| RS22-7 "1,5" refused beside the field, in Issue and Change limit | pass |
| axe-core, 75 ms delay, tokens | not checked |

Screenshots: request-log at 390 light, 1366 light and dark; api-keys limit refused, revoked dialog.

Notes (not blocking):
1. Type column cuts "Batch scrape" to "Batch sc..." at every width where it shows (96 px, needs 114).
2. At 897 px the address drops to 167 px (358 px at 896), 18 of 51 cut; 294 px at 1024.
3. At 390 px the header reads "Address or qu..." and the address has 124 px.
