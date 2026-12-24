# UI rules

These rules apply to every page and component you build. A separate reviewer with fresh context checks each page against the QA checklist at the end. You never review UI you built yourself.

## 1. Principles

- **Borrow, don't invent.** Before you build a pattern, name 2–3 well-regarded products that solve it. Report what you borrowed from each. Agents are bad judges of what looks good, so the references decide.
- **Firecrawl's web dashboard is never a reference.** Don't use its layout, flows, navigation or wording. Replacing how it works is the point of this project.
- **shadcn/ui is the baseline** for component anatomy, states, spacing, radius, focus rings and token names. Use its docs to decide how a component should look and behave. Build it in Blazor (interactive server) with scoped CSS, as own components the way Maxi10022/outreach does.
- **Fit the task.** Forms are fine where they fit. Use other modern patterns where they fit better: graphs for pipelines, triage queues for review, canvases for visual config, inline editing for settings.
- **Less on screen.** Show only what the user needs to decide or act. Put details behind hover, expand or a side panel.

## 2. Brand

| Token | Hex | Use |
|---|---|---|
| Amber | `#FFB224` | The main button, with dark text on it, and small accents such as a live dot. Never navigation, charts, large areas or text on a light surface. |
| Stone 950 | `#14121A` | Text on light surfaces and on amber |
| Stone 900 | `#1E1C24` | Dark pages |
| Stone 800 | `#2A2730` | Dark cards |
| Stone 100 | `#ECEAEB` | Text on dark surfaces |

- Neutral scale: stone, the greys of Ember's shell. `tokens.css` has all steps.
- Green, blue and red stand for states alone. Links are neutral.
- **Logo:** Ember, the stone spider, alone or above the lettering (`Logo`, files in `src/Crawlstone.Ui/wwwroot/brand/`). It is pixel art: show it at whole multiples of its grid only, icons at 16, 32 or 64 px.
- Typeface: Space Grotesk (400 to 700), self-hosted woff2. Numbers in tables use tabular figures. Code uses JetBrains Mono.
- Destructive actions use a neutral button plus a confirmation dialog that names the effect. Red goes only on the small icon or the confirm button's border. Never use a filled red button.
- Light and dark themes are built from the same semantic tokens.

## 3. Tokens

There are two layers of CSS custom properties:
1. Brand tokens (§2).
2. Semantic tokens with shadcn names: `--background`, `--foreground`, `--card`, `--popover`, `--primary`, `--secondary`, `--muted`, `--accent`, `--destructive`, `--border`, `--input`, `--ring`, `--radius`, plus `--success`, `--warning`, `--info`.

Components use semantic tokens only. Spacing sits on a 4 px grid. Base UI text is 14 px, secondary text 13 px. Motion lasts 150–200 ms and respects `prefers-reduced-motion`. Icons are Lucide, inline SVG.

## 4. Content rules

- No internal identifiers anywhere. That means no GUIDs, database ids, version numbers or raw enum names. Business identifiers people actually use are fine.
- No KPI tiles in the style "{number} {thing}" (e.g. "16 Delivered"). Put counts in sentences, tables, or charts with axes.
- Don't tack an explanation onto a sentence with a dash. Write a second short sentence.
- Don't invent decorative descriptions. Text states only facts the system knows.
- Keep it short and in sentence case. Buttons are verbs ("Rotate key", not "Rotation").
- Show times as relative ("2 h ago"), with the absolute time on hover.
- Empty state: one sentence and one action. Error: what happened and what to do.
- Don't add artificial whitespace padding or alignment in code.

## 5. Reference products per pattern

Pick from this list, or add your own for patterns it doesn't cover:

| Pattern | Look at |
|---|---|
| Notifications inbox | GitHub notifications |
| Pipeline / run graph | GitHub Actions |
| Lists, tables, triage, shortcuts | Linear |
| Command palette | Linear, Raycast, Vercel |
| Settings pages | Vercel, Stripe Dashboard |
| API keys | Stripe, OpenAI |
| Setup wizard / onboarding | Stripe onboarding, Vercel new project |
| Chat, tool calls, agents | Claude.ai, Claude Code on the web |
| Visual editor | Webflow Designer, Figma |
| Node / routing canvas | n8n, React Flow examples |
| File browser | GitHub file tree, VS Code explorer |
| Version history | Google Docs, Figma |
| Audit log | GitHub, Vercel |
| Job / queue controls | Inngest, Trigger.dev |
| Charts | Vercel Analytics, Plausible |
| Keyboard review queue | Superhuman |
| Quick lookup | macOS Spotlight, Raycast |

## 6. Layout and interaction

- Desktop first (1440 and 1024 px wide), still usable on tablet. These must also work at phone width: sign-in, API keys and job detail.
- Table headers are sticky. Long lists are virtualized and use keyset paging.
- Side panels (sheets) show detail without losing the list. Deep work gets a full page.
- Use optimistic UI only where a rollback is clear. Everywhere else, show an inline pending state.
- Every destructive or costly action confirms with its exact effect.
- Every canvas UI has a list alternative that works with the keyboard.
- Every page has empty, loading (skeleton), error (with retry) and no-permission states.
- Command palette on Ctrl+K and a shortcut sheet on `?`.

## 7. Accessibility

WCAG 2.2 AA: contrast, full keyboard use, visible focus, labels, ARIA on custom widgets, live regions for streaming text and toasts.

## 8. Process

1. **Before building:** do reference research (§1, §5) and write down what you'll borrow.
2. **Build** using tokens only.
3. **QA:** a fresh reviewer runs the checklist below and attaches screenshots to the report. Nothing counts as done until it passes.

### UX QA checklist (per page)

1. Screenshots at 1440 and 1024 px, light and dark. Phone width where §6 requires it.
2. States: empty, loading, populated, long content, many items, error, no permission.
3. Keyboard pass: every action reachable, focus order sane, shortcuts documented.
4. axe-core: no serious or critical violations.
5. Content rules (§4): no ids, no number tiles, no dash clauses, short copy.
6. References: which products were compared, what was borrowed, side-by-side notes. Citing Firecrawl's dashboard fails the check.
7. Tokens: no raw colors or spacing values outside the token files.

## Report

For each page or work package, report:
- what you built
- which references you used and what you borrowed
- what you verified (commands and their results)
- the screenshot index
- any open questions

Never call unrun or unchecked UI done.
