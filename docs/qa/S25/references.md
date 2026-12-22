# S25 references: jobs list and job detail

Public documentation only, read on 2026-12-22. No product's running dashboard or screenshots were seen, so nothing here is
about their layout beyond what the text says. Firecrawl's dashboard was not looked at.

| Product | Page opened | What it said |
|---|---|---|
| Trigger.dev | `trigger.dev/docs/runs` | Statuses split into waiting, executing and final; a run in progress can be cancelled from the dashboard; a finished run can be replayed. The page does not describe the run list or the detail view. |
| Inngest | `inngest.com/docs/platform/monitor/inspecting-function-runs` | A runs list filtered by status, time and app; a run's detail with trigger, status, error and a timeline of steps, a failed step opening to its errors and timings; Rerun, with a warning to check side effects first. |
| GitHub Actions | `docs.github.com/.../re-run-workflows-and-jobs`, `.../cancel-a-workflow-run` | Cancel and re-run are single buttons at the upper right of a run's page; a re-run uses the same inputs; re-running has a time limit. |

## Borrowed

- **List** (all three): one row per run with its status in words, newest first, filtered by status and kind.
- **Head of a run** (GitHub Actions): what the run is as the title, its state and who started it under it, "Cancel job"
  or "Run again" at the upper right, only the one that applies.
- **Outcome first, parts below** (Inngest): status, progress and error at the top, then the pages; a row opens its own
  result and error beside the list.
- **Run again warns of effects** (Inngest): the dialog names the stored headers, actions and webhook that act again.
- **A new run, not the same one** (Trigger.dev's replay): the old job stays as it was and the page moves to the new one.

## Left out

- A timeline or trace of steps: a job's pages are alike and many, so a table with a state filter says more.
- Editing the input before running again (Trigger.dev): the request holds secrets that no page shows.
- Re-running only the failed pages (GitHub Actions' failed jobs): the engine has no such command.
- Search expressions over results (Inngest), and ids shown for support (Inngest): ui-rules §4 keeps ids off the screen,
  "Copy job ID" is in the overflow menu.
