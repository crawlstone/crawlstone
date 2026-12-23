# S09 UX QA: design system, shell, palette, shortcuts, access documents

Result: **BLOCK** (one finding: typed letters get lost on a slow line). Second look, only at what changed since
85c1359, on `slice/S09` at 71e2f24. Chromium only, app in Development on 5110 with database `crawlstone_s1`.

Builder's fix, not yet reviewed: finding 1 is fixed, `typing.js` at 25, 75 and 200 ms kept all 120 tries whole and
`keys.js` passed on three fresh starts.

History: the first review (fd4a0d6) was **BLOCK**: No access named no group, and the error document had no retry.

## Blocking

1. **Command palette, combobox and text input lose typed letters when the server is not close.** With 75 ms added
   each way, "keyboard short" arrives as "kebadsot" and "docs.example.net" as "dceal.t" (Key name) or
   "dosexmlent" (Host). With 25 ms each way the palette lost a letter in 1 of 12 tries. On localhost nothing is
   lost. Screenshot `palette-lost-letters-1440-light.png`, script `tools/qa/typing.js 5110 75`.
   Cause: `value="@..."` with `@oninput` lets an older render overwrite what was typed since. Palette, combobox and
   `Textarea` come from this slice; `Input` is older and was measured too. `Textarea` has the same markup and was
   not measured.
   Fix: `@bind:get`, `@bind:set` and `@bind:event="oninput"` in all four. Tried on the palette alone, then
   reverted: every letter arrived at all three typing speeds.

## The first review's findings

| Finding | Now |
|---|---|
| No access names no group | Fixed: "the Authentik group crawlstone-admins" |
| Error document has no retry | Fixed: "Try again" sends a GET to the failed address with its query. Not checked after a failed POST |
| Shortcut sheet focus on the switch | Fixed: opens on Close |
| Switch ring cut flat | Fixed, both themes |
| Palette input double frame | Fixed. No ring; the caret and the highlighted entry show focus, which is clear enough |
| Native `Select` popup, placeholder listed | Fixed: own list, mouse and keyboard, also in a dialog; Escape closes the list first |
| Breadcrumbs share a name | Fixed: "Breadcrumb" and "Example trail" |
| Gallery and not-found top bar say "Crawlstone" | Fixed: "Components", "Page not found" |
| Sidebar brand | Fixed: icon and "Crawlstone", the icon alone when collapsed |
| Palette placeholder cut at 320 px | Fixed |
| Access documents' layout in `references.md` | Updated |

## Notes

- `keys.js` right after a fresh start failed 3 checks on 2 of 3 restarts. This is finding 1, not dead shortcuts:
  the first render is slow, "api k" arrives as "ak" or "a k", Enter finds nothing, and the palette stays open for
  the `?` checks. A warm app passes all checks.
- Shortcuts are also dead until the circuit connects: `?` worked 0.1 to 0.6 s after the heading showed on
  localhost, and about 1.5 s after it with Chromium's 200 ms latency emulation. A person would hardly notice, but
  a `Ctrl+K` pressed that early goes to the browser.

## Checklist

| Item | Result |
|---|---|
| 1 Screenshots | The builder's set stands; reshot to scratch and spot-checked. Added the finding's screenshot |
| 2 States | Pass for the two documents; 320 px has no sideways scroll on shell, access, error and not-found |
| 3 Keyboard | No trap. `keys.js` passes warm and fails on a fresh start (finding 1) |
| 4 axe-core | 0 serious, 0 critical in `shots.js`; `states.js` reported no violation |
| 5 Content rules | Pass: no ids, number tiles or dash clauses seen |
| 6 References | Not rechecked beyond the access documents' layout note |
| 7 Tokens | Not rechecked |

Not checked: screen reader, other browsers, the reconnect banners again, the build's tests.

## Screenshots

Names are `<page>-<state>-<width>-<theme>.png`.

| Page or state | Widths | Themes |
|---|---|---|
| `shell`, `palette`, `palette-empty`, `shortcuts`, `account` | 1440, 1024 | light, dark |
| `shell`, `navigation`, `palette`, `palette-empty`, `shortcuts`, `account` | phone | light, dark |
| `access-denied` | 1440, 1024, phone | light, dark |
| `sign-in-failed`, `error` | 1440, 1024, phone | light, dark |
| `gallery`, `dialog`, `sheet`, `popover`, `menu`, `select`, `combobox`, `toast` | 1440, 1024 | light, dark |
| `reconnect` | 1440 | light |
| `reconnect-failed`, `reconnect-rejected` | 1440, phone | light |
| `collapsed` (sidebar), `navigation-focus` | 1440, phone | light |
| `palette-lost-letters` | 1440 | light |
