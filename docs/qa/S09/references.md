# S09 references: design system, shell, command palette, shortcuts

Firecrawl's dashboard was not looked at. Pages read on 2026-12-22 are linked; the others are from product knowledge,
which is said so.

## Component anatomy and states

- **shadcn/ui** (ui.shadcn.com/docs/components, Command page read; the others from knowledge). Borrowed: parts and
  states of every control, the focus ring outside the control, muted popover surfaces, `CommandDialog` with an input
  on top, grouped results, shortcut hints at the end of a row and a visible "No results." line. Left out: Radix
  portals, Tailwind classes and the `cmdk` library; the components are Crawlstone's own with scoped CSS.
- **WAI-ARIA Authoring Practices** (combobox, listbox, menu button, tabs, radio group; from knowledge). Borrowed: the
  keys of each pattern and roving `tabindex`.

## Select

- **WAI-ARIA Authoring Practices**, select-only combobox (from knowledge). Borrowed: the trigger keeps focus and points
  at the active option, its keys, type-ahead, Escape keeping the value. The arrows wrap, unlike the APG example, as
  they do in Crawlstone's menu and combobox. Left out: Page Up and Page Down.
- **shadcn/ui** Select (from knowledge). Borrowed: the popup as wide as the trigger and a check on the chosen item.

## Shell

- **Linear** (app shell, from knowledge; the public docs page on the conceptual model says nothing about keys).
  Borrowed: a quiet sidebar whose current entry is a filled row, a slim top bar with the location on the left and
  actions on the right, `g` then a letter to jump. Left out: favourites, nested teams, the sidebar's own search field.
- **Vercel dashboard** (from knowledge; the command menu docs URL answered 404). Borrowed: breadcrumbs as the top
  bar's title, one account menu at the right end that holds the signed-in name and sign-out, a "search or run a
  command" button with its key shown beside it. Left out: the team and project switchers, since Crawlstone has one tenant.

## Command palette

- **Linear, Raycast, Vercel** (from knowledge). Borrowed: Ctrl+K anywhere, groups "Go to" and "Actions", the current
  entry marked by a filled row, Enter runs it, Escape closes and returns focus. Left out: nested pages inside the
  palette and recent items, which need history Crawlstone does not keep.

## Shortcut sheet

- **GitHub** (docs.github.com, keyboard shortcuts, read). Borrowed: `?` opens a dialog that lists the shortcuts,
  `g` then a letter as a sequence, and a switch that turns single-character shortcuts off (WCAG 2.1.4). Left out:
  page-specific lists, since no page has its own keys yet.

## Connection banner and error state

- **Linear and GitHub** (from knowledge). Borrowed: a small banner that says the connection is lost and that Crawlstone is
  trying again, with a reload button only once trying has stopped; a failed page shows its error inside the frame.
  Left out: a countdown to the next attempt and a full-screen overlay.

## Access documents

- **GitHub 404 and Vercel's access denied page** (from knowledge). Borrowed: the mark, one heading, one sentence
  that names what is needed and one or two actions, left-aligned in a centred column. Left out: illustrations.
