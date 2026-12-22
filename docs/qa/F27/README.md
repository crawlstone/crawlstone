# F27: a job's warnings (UX review)

Verdict: PASS. Run with `tools/qa/f27.js` against the build on 5120 (demo data, one warning) and a throwaway worktree
on 5130 whose `JobWarnings` returned 40 sentences for every job. The worktree is removed and nothing of it committed.

## Checklist

| Item | Result |
|---|---|
| 1 Screenshots | List 1440, 1024, 768 and job page 1440, 1024, 768, 390, light and dark, all looked at; 12 kept |
| 2 States | None, one, many closed and open, long name, expired, running while open: pass, see finding 2 |
| 2 Not checked | Loading, error, empty and no permission: F27 adds nothing to them |
| 3 Keyboard | Pass at 1440 and 390: Tab to the summary, Enter opens, Tab into the box, arrows, PageDown and End scroll it, Tab leaves to the page filter, Space closes. Focus is visible |
| 4 axe-core | No violation on any state |
| 5 Content | No ids, tiles or dashes. The sentence itself is hard to read, finding 1 |
| 6 References | From memory, not opened: GitHub Actions' annotations (warning triangle, count, list behind it) |
| 7 Tokens | New CSS uses tokens only |
| 75 ms each way | Double click on the sign opens the job; click and double click on the summary leave it open |

Sign contrast: 5.02:1 light, 12.08:1 dark, 16 px. A running batch of 80 pages kept the box open and at the same scroll
position through four looks 5 s apart. Opening the box moves the pages down 152 px, however many warnings there are.

## Findings

1. Note, fix soon. "12 pages were read without the actions, which run only on the site that was asked for, and not over
   http when that is https." A stranger doesn't know which actions, and "and not over http" reads as if the pages were
   not read over http. Proposed: "12 pages were read without the job's clicks and typing. Those run only on the site
   that was asked for, never over http if that address was https."
2. Note. At 768 px an expired job with a warning shows no name at all (link 0 px wide): "expired" and the sign fill the
   column. Without the sign it is 15 px, so it was unreadable before. Other warned names lose a letter or two
   ("shop..."). A wider Job column or a minimum width for the name would fix it.
3. Note. No page of the job says which pages were read without actions.
4. Note. The open box has no border, and at 1440 it can end exactly between two lines. Headless Chrome hides
   scrollbars, so whether a real one shows that there is more is unchecked. The bullets touch the focus outline.
5. Note, only once there is a second kind of warning: the list joins all of them into one tooltip and label (3,500
   characters with 40).

## Screenshots

| File | Shows |
|---|---|
| `list-one-1440-light`, `list-one-1024-dark`, `list-one-768-light` | The sign beside help.example |
| `job-one-1440-light`, `job-one-1024-dark`, `job-one-390-dark` | One warning under the progress |
| `job-many-closed-390-light` | "40 warnings", closed |
| `job-many-open-1440-dark` | The box, open |
| `job-many-focus-390-light` | The box with focus, scrolled to the end |
| `job-running-open-1440-light` | Still open while the job runs |
| `list-expired-768-light` | Finding 2, last row |
| `job-expired-1440-light` | Warnings of an expired job |
