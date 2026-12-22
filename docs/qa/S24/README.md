# S24 playground: UX QA

Result: **BLOCK**. Checked on 2026-12-22 in Chrome at the head of the slice (`f97dc5f`), with `tools/qa/s24.js`,
`tools/qa/s24-more.js`, `tools/qa/s24-site.js` and throwaway probes (slow line: 75 ms each way).

## Checklist

| Item | Result |
|---|---|
| 1 Screenshots 1440 and 1024, light and dark | Pass. Phone width is not required for this page |
| 2 States | Fail (finding 1). Unchecked: no permission, a search with no result |
| 3 Keyboard | Pass, with notes |
| 4 axe-core | Pass: 0 serious, 0 critical. 4 moderate, 4 minor, all from fetched content in the search sheet |
| 5 Content rules | Fail (findings 2 and 3) |
| 6 References | Pass: `references.md`. Not reopened by this review |
| 7 Tokens | Pass: no raw color or spacing value in the playground's styles (breakpoints only) |
| Slow line | Typed text kept in every field tried. One repeated action (note) |

## Blocking

1. **Scrape seems to do nothing when a hidden field is wrong.** Put `nonsense` in Headers (or `-3` in Pages read of a
   document), close More options, press Scrape at 1440x900: the group opens, the message is far below the fold, focus
   stays on Scrape, the result pane stays empty. Same for a late step in a long list of actions. Fix: focus the first
   invalid field, as the empty address already does.
2. **A failed action is told in code.** "It happened during actions[0] (click `#consent`)." and "actions[1] (script)
   threw an error.", also under Attempts. The index counts from 0 while the list says "2. Run a script", and the
   backticks show. Fix: name the step as the list does ("Step 2, Run a script").
3. **The PDF of an action downloads under a random token** (`pcLXxO-z25sK8…PdOYuPA46QTbZHxaw.pdf`). Fix: name it
   after the host, as the Markdown and HTML downloads are.

## Notes

- "Scrape this page" leaves focus on the body, and replaces the history entry, so Back doesn't return to the results.
  The Search tab still holds them.
- Slow line: a double click on an entry of "Add action" adds two steps.
- "New scrape" from the palette, on the playground, clears the address but keeps the old result and doesn't focus it.
- A script written with `return` fails with "threw an error"; nothing says it has to be an expression.
- Screenshots have no Download button.
- An error has no retry button of its own; Scrape or Search does it. The outage card says "unavailable" twice.
- Country `zz9` is accepted without a word on a scrape.
- Cancel takes the place of Copy request, so a second late click opens that menu.
- The action menu overlaps the sidebar by a few pixels. At 768 px the result's tab strip is cut after "Images".

## Worked

Real scrape (Wikipedia) and real search with pages; all ten actions added and checked for their fields; screenshot,
PDF and HTML outputs; copy and download of Markdown, HTML and raw HTML; copy as cURL and C#; the sheet with source,
Esc and focus return; tabs switched during a run; cancel; a 2,000 character address; the SearXNG outage.

## Screenshots

| Files | Widths and themes |
|---|---|
| `action-failed-<width>-<theme>.png` | all four |
| `actions-invalid-<width>-<theme>.png` | all four |
| `actions-menu-<width>-<theme>.png` | all four |
| `actions-result-<width>-<theme>.png` | all four |
| `hidden-invalid-<width>-<theme>.png` | all four |
| `scrape-arabic-<width>-<theme>.png` | all four |
| `scrape-cancelled-<width>-<theme>.png` | all four |
| `scrape-empty-<width>-<theme>.png` | all four |
| `scrape-error-<width>-<theme>.png` | all four |
| `scrape-invalid-<width>-<theme>.png` | all four |
| `scrape-links-<width>-<theme>.png` | all four |
| `scrape-long-<width>-<theme>.png` | all four |
| `scrape-nothing-<width>-<theme>.png` | all four |
| `scrape-options-<width>-<theme>.png` | all four |
| `scrape-real-<width>-<theme>.png` | 1440 light |
| `scrape-refused-<width>-<theme>.png` | all four |
| `scrape-result-<width>-<theme>.png` | 1024 dark, 1024 light, 1440 dark, 1440 light, 768 light |
| `scrape-running-<width>-<theme>.png` | all four |
| `scrape-source-<width>-<theme>.png` | all four |
| `script-failed-<width>-<theme>.png` | 1440 light |
| `search-empty-<width>-<theme>.png` | all four |
| `search-invalid-<width>-<theme>.png` | all four |
| `search-outage-<width>-<theme>.png` | all four |
| `search-real-<width>-<theme>.png` | 1440 light |
| `search-result-<width>-<theme>.png` | all four |
| `search-sheet-<width>-<theme>.png` | all four |

## Second look

Result: **PASS**. Checked on 2026-12-22 at `df6ebfe` with `tools/qa/s24-again.js` and `tools/qa/s24.js ... use`. The
sections above describe `f97dc5f`.

- The three blocking findings are fixed: a wrong header takes the focus in view; a failed step reads "step 2, Click
  (“#consent”)"; an action's files are named after the host (`127.0.0.1.PDF 1.pdf`).
- Notes fixed: "Scrape this page" focuses the address and Back returns to the hits; "New scrape" starts empty, also with
  headers typed; screenshots have a download link named after the host; a failure has "Try again", with a warning when
  there are actions, and focus lands on Scrape.
- States: a search without results says "Nothing found. Try fewer or other words." (a stand-in provider without hits).
- axe: no violation on `hidden-invalid`, `action-failed`, `actions-result`, `search-nothing`, both widths and themes.
- Keyboard, hostile page, huge page, copy and download: every `s24.js use` check passes, nothing in the console.
- Screenshots: those four states were replaced or added, plus `scrape-new-1440-light.png`.
- Unchecked: no permission (Development signs everybody in as admin), the slow line, the 768 px width, a script with
  `return`, an unknown country.

## The model's formats and the settings tests

Result: **PASS**. Checked on 2026-12-22 at `618cdeb` with `tools/qa/s24-llm.js` (parts `play`, `nomodel`, `tests`,
`brave`, `after`, `secret`, `slow`), `tools/qa/s24-site.js` as the model and `tools/qa/secret-conflict.js 5225 75`.
Only what is new was checked: the JSON and Summary formats, the Test buttons, the signing secret's questions.

| Item | Result |
|---|---|
| 1 Screenshots 1440 and 1024, light and dark | Pass: 23 states |
| 2 States | Pass. Unchecked: no permission, a Serper test, a change by somebody else under a shown result |
| 3 Keyboard | Pass: Test keeps focus while it runs; Rotate asks with focus on Cancel and Esc returns to the button |
| 4 axe-core | Pass: no violation on any of the new states |
| 5 Content rules | Pass, with a note |
| 6 References | Not reopened: `references.md` |
| 7 Tokens | Pass: no raw color or spacing value in the changed styles |
| Slow line, 75 ms each way | Typed prompt, schema and model name kept; a double click on Test shows one result |

A test's result leaves once a setting of its section is saved or reset. Unsaved input, in the same row or another,
disables the button and says why. `secret-conflict.js` passed all nine checks.

### Notes

- A refused schema is told in the API's words ("The schema of “json” is not valid: “#” has a “type” that is not
  allowed."), twice: under the field and in the result pane.
- Without a model, the warning after a run names "Settings, LLM" without a link. The form's note has one.
- A replaced signing secret still has its Copy button, although the text says it no longer works.
- Brave could not be made unreachable here: it refused the key with and without `HTTPS_PROXY`. The wording for an
  unreachable service was seen with SearXNG and the model.

### Screenshots

Each as `<state>-<width>-<theme>.png` in all four:

- Playground: `json-words`, `json-schema`, `json-both`, `json-neither`, `json-broken`, `json-refused`, `summary`,
  `model-running`, `no-model`, `no-model-run`.
- Settings: `tests-none`, `search-ready`, `search-works`, `search-refused`, `search-unreachable`, `llm-running`,
  `llm-works`, `llm-refused`, `llm-unreachable`, `llm-unsaved-same`, `llm-unsaved-other`, `secret-ask`,
  `secret-replaced`.
