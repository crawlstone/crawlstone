# UI rules

They hold for every page and component.

## Principles

- **Borrow, don't invent.** Before you build a pattern, look at two or three good products that solve it, and say what
  you borrowed. shadcn/ui is the baseline for anatomy, states, spacing and focus rings. Linear is a good model for
  lists and shortcuts, Vercel for settings, Stripe for API keys, GitHub for the audit log, Trigger.dev for jobs.
- **Firecrawl's dashboard is never a reference.**
- **Less on screen.** Show what the user needs to decide or act. Put details behind hover, expand or a side panel.

## Brand and tokens

| Token | Hex | Use |
|---|---|---|
| Amber | `#FFB224` | the main button, with dark text, and small accents. Never navigation, charts, large areas or text on light |
| Stone 950 | `#14121A` | text on light surfaces and on amber |
| Stone 900 | `#1E1C24` | dark pages |
| Stone 800 | `#2A2730` | dark cards |
| Stone 100 | `#ECEAEB` | text on dark surfaces |

- Components use the semantic tokens of `tokens.css` only (`--background`, `--primary`, `--border`, …). Both themes are
  built from them.
- Spacing sits on a 4 px grid. Text is 14 px, secondary text 13 px. Motion lasts 150 to 200 ms and respects
  `prefers-reduced-motion`.
- Space Grotesk for text, with tabular figures in tables. JetBrains Mono for code. Lucide icons as inline SVG.
- Green, blue and red stand for states alone. Links are neutral.
- Ember, the logo, is pixel art: show it at 16, 32 or 64 px, never in between.

## Words

- No internal identifiers: no ids, version numbers or raw enum names.
- No number tiles such as "16 Delivered". Put counts in sentences, tables or charts with axes.
- Short, in sentence case, and only facts the system knows. Buttons are verbs: "Rotate key", not "Rotation".
- No explanation tacked on with a dash. Write a second sentence.
- Times are relative ("2 h ago"), with the exact time on hover.
- An empty state is one sentence and one action. An error says what happened and what to do.

## Layout and interaction

- Built for 1440 and 1024 px, usable on a tablet. Sign-in, API keys and job detail also work on a phone.
- Every page has an empty, a loading (skeleton), an error (with retry) and a no-permission state.
- Table headers stick. Long lists are virtualized and use keyset paging.
- A side panel shows detail without losing the list. Deep work gets a page.
- Destructive or costly actions ask first and name the exact effect. The button stays neutral; red is only on its icon
  or border.
- Show pending state inline. Be optimistic only where a rollback is clear.
- Ctrl+K opens the command palette, `?` the shortcuts.
- WCAG 2.2 AA: contrast, full keyboard use, visible focus, labels, live regions for toasts and streaming text.

## Review

Whoever built a page doesn't review it. A fresh `crawlstone-ux-reviewer` checks:

1. Screenshots at 1440 and 1024 px, light and dark, and phone width where it applies. They go to `.context/qa/`, never
   into a commit.
2. Every state, with long content and with many items.
3. A keyboard pass: every action reachable, focus order sane.
4. axe-core: no serious or critical violation.
5. The rules above for words and tokens.

What nobody checked is reported as unchecked, never as done.
