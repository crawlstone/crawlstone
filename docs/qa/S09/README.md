# S09 UX QA: design system, shell, palette, shortcuts, access documents

Result: **BLOCK** (two findings on the documents). Reviewed on branch `slice/S09` at fd4a0d6, Chromium only, app in
Development on 5110 with database `flint_s1`, no demo data.

## Blocking

1. **No access document, every width.** It says "the group that may use Flint" but does not name the group, which
   `docs/plan/60-dashboard.md` §2 requires. A refused person cannot tell the administrator what to add them to.
   Fix: put the configured `Authentik:RequiredGroup` into the sentence in `AccessDeniedDocument.razor`, with a test.
2. **Error document, every width.** The text says "Try again" but the only action is "Go to activity", so there is
   no retry (`docs/ui-rules.md` §6, "error (with retry)"). Fix: a "Try again" button that reloads the failed
   address, with "Go to activity" as the second action or dropped.

## Notes

- Shortcut sheet: focus starts on the "Single-key shortcuts" switch, so Space or Enter right after `?` turns the
  shortcuts off. Start on the close button.
- Shortcut sheet: the switch's focus ring is cut flat at the bottom by the sheet's scroll area.
- Command palette: the input's focus border lies on the panel edge and reads as a double frame. shadcn's
  `CommandDialog` has a borderless input with a divider below.
- Country `Select`: the open list is the browser's square native popup, unlike the menu and combobox, and lists the
  placeholder "Choose a country" as an entry.
- Gallery: axe reports moderate `landmark-unique`, since the demo breadcrumbs and the shell's share a name.
- Gallery and not-found page: the top bar says "Flint" and no sidebar entry is active.
- Brand: the sidebar shows the whole weboost wordmark where the plan says the icon, and the collapsed sidebar shows
  no brand. Older than this slice.
- At 320 px the palette's placeholder is cut off.
- `references.md` says the access documents have a centred mark; mark and text are left-aligned in a centred column.

## Checklist

| Item | Result |
|---|---|
| 1 Screenshots | Done: 1440 and 1024 in both themes, 390 for shell and documents |
| 2 States | Fail: the two documents above. Gallery shows loading, empty, error, no permission, long text |
| 3 Keyboard | Pass, no trap: `keys.js` 19 of 19, plus tab order, skip link, palette arrows, single keys off |
| 4 axe-core | Pass: 0 serious, 0 critical on every shot of `shots.js` and `states.js` |
| 5 Content rules | Pass: no ids, number tiles or dash clauses seen |
| 6 References | Pass with the notes above; Firecrawl is not cited. Compared from knowledge, not side by side |
| 7 Tokens | Pass: the only raw size in component CSS is one `767.98px` media query |

The builder's claims about `keys.js` and `shots.js` held: rerun, same results, and `shots.js` rewrote its
screenshots without a changed byte. The console lines are the intended 401, 403 and 500.

Not checked: screen reader, other browsers, the error boundary in a running app, the build and the test suite. The
failed, paused and rejected reconnect banners were forced by setting their class, not provoked. Items past the
reconnecting banner therefore show looks and wording only.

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
