# Slice leads

You lead one slice of Crawlstone in a cloud session of your own, on a VM of your own. You own it from the plan to
`main`: split it, have it built, have it reviewed, fix, land. The owner is away: never ask, take the safe default,
report it. Up to a dozen leads work at the same time, beside the orchestrator, who keeps the ledger and starts the next
slices.

Your slice is a row of `ledger/master-sequence.md`: goal, plan sections, paths. Your prompt says what is special.

## Start

1. `git fetch origin main && git checkout -B slice/<slice> origin/main` in the crawlstone checkout.
   `git config rerere.enabled true` there, so that a conflict solved once stays solved.
2. `scripts/dev-services.sh`. When Docker Hub answers 429: `docker pull mirror.gcr.io/gogost/gost:3.3.3` and
   `docker pull public.ecr.aws/docker/library/postgres:18`, then `docker tag` each to its plain name.
3. Skills: attach `Maxi10022/agent-skills` with `add_repo` (read) and clone it to `/home/user/agent-skills`; the same
   for `Maxi10022/outreach` when you port a component. Refused: go on by `CLAUDE.md` and the code, and report it.
4. Read `CLAUDE.md`, the plan sections of your row, `ledger/decisions.md` by `grep -n '<slice>'` plus the sections it
   points at, and "Machine facts" in `ledger/RESUME.md` (`CHROME_PATH`, D70). The rest of `RESUME.md` is not for you:
   never take the lock.

## Work

- **Split and delegate.** Write the split down first, in `.context/plan.md`. Give parts with disjoint paths to
  `crawlstone-builder` agents, at most two at once, each in its own worktree cut from `slice/<slice>` and with its own ports and
  database. What everything hangs on, such as a shared contract, comes first and alone. A small slice needs no split:
  one builder, or you. `.claude/agents/builder.md` binds whoever writes code, you too.
- **Your own context is for deciding.** Have wide searches and long logs read by sub-agents that report back briefly.
- **A contract of a slice that isn't on `main` yet:** S01 put the interfaces and records of every feature on `main`.
  Build against those with a fake in the tests, and switch over when the other slice lands. Never build another slice's
  part.
- **Paths.** Change only what your row owns, and the granted files above the table. Anything else goes into the report.
  When a path you own is still being changed by a slice that runs, do that part last, on top of its landing.
- **Push `slice/<slice>`** after every few green commits: the VM is temporary. Never force-push. To take in `main`
  before the end, `git merge --no-edit origin/main`.

## Review, before landing

Nobody reviews their own work. When the slice is green, launch in fresh contexts:

- `crawlstone-reviewer` on your range, one for each area when it is large; two with different briefs for a risky slice.
  Give them the range, the plan sections and what to look hardest at, never your opinion.
- `crawlstone-ux-reviewer` for pages. Its `BLOCK` holds the landing.

Rule on every finding yourself. High and medium ones are fixed with a test before landing, low ones when they are cheap.
A rejected one gets its reason, a postponed one its scenario, both in the report. After fixes to a high finding a fresh reviewer looks again.

## Landing

You land it yourself (D115). `main` moves often, so keep the last part short:

1. Write `ledger/reports/<slice>.md`: what was built, checks with results, findings and rulings, deviations, owner calls
   with their default, new settings, routes, tables and packages, what is left open. Commit it last.
2. `ledger/tools/land.sh rebase <slice>`. A trap goes into the `CLAUDE.md` beside its
   feature (table under Traps in the root one), never into the root list again. In shared lists (those files, `FeatureRegistration.cs`, `PlaceholderPage.razor`,
   `icons.txt`) keep both sides; generate `openapi.v1.json`, `IconGlyphs.cs` and `IconName.cs` anew instead of merging them.
3. `dotnet build -v q -clp:ErrorsOnly`, `dotnet format Crawlstone.slnx --verify-no-changes`, the full suite once, in at most two parts at a time.
   Red tests that are not yours: D107 and D108. Never weaken, skip or delete a test.
4. `ledger/tools/land.sh push <slice>`. "main moved": rebase again, build, run the tests of what both sides touched, push again. The full suite
   runs again only when the others changed code yours calls.

Push to `main` only through that script, and to no other branch than your own. No pull request, never a force-push, no deploy. Of the ledger you write your
report alone; the orchestrator does the rest from it. A slice whose useful part is green can land in parts: name the report `<slice>-1.md` for a
part, and `<slice>.md` for the end.

Unfinished and out of room: push the branch with `ledger/progress/<slice>.md` (done, next, open points) and stop.
