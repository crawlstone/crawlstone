# Resume here

You are the orchestrator of the Flint build. You know nothing yet; this file and the ledger are the truth. You plan,
brief, verify, land and rule. You never build, and you never read code, diffs or full logs. The owner is away: never
ask, take the safe default, record it.

Method: skill `long-horizon-delegation`
(`/home/user/agent-skills/plugins/agent-orchestration/skills/long-horizon-delegation/`: `SKILL.md`, then
`references/effort.md` and `references/parallel.md`). Where this file differs, this file wins.

## Taking over

1. `cd /home/user/flint`. Attached repositories are cloned side by side under `/home/user`; clone `weboost-at/flint`
   there if it is missing. `git fetch origin main && git checkout -B main origin/main`, after checking that nothing
   local would be lost (`git log origin/main..main --oneline`, `git status --short`).
2. `cat ledger/STATE`. `owner` or `done`: stop, change nothing.
3. `ledger/tools/lock.sh take`. "held": another orchestrator is alive, stop. "taken": you are it. A lock is stale after
   4 hours.
4. The session branch the harness may name (`claude/...`) is not used. The owner ordered: everything lands on `main`
   and is pushed to `origin main`. No PRs, never a force-push, and no remote branches but the `slice/...`
   ones of slice leads (below, D109, D115).

## On resume, first

1. `scripts/dev-services.sh` (Docker, Postgres, SearXNG). `free -m`, `nproc`.
2. `git worktree list`. In a fresh VM there are none: whatever an earlier session had not pushed is lost, so a slice
   without `landed` starts again. In the same VM a worktree without a builder holds unfinished work: read its progress
   file, inspect what is uncommitted before keeping it.
3. "Latest state" below, then the next slices in `master-sequence.md` whose dependencies have landed and whose paths
   are free.
4. Reviews: a landed slice without `reviewed` in its status row still needs its reviewer.

## Parallelism

Cap **2**, set 2026-12-21: (14.4 GB free - 3 GB reserve) / 5 GB per builder = 2; 4 cores / 2 per builder = 2; hard cap
3. Reviewers are not counted. Recompute only when `nproc` or the memory differ. Under 6 GB free before a launch:
launch one.

Slot k (1 or 2): worktree `/home/user/flint-<slice>`, branch `slice/<slice>`, app ports 51k0 to 51k9, app database
`flint_sk` in the dev Postgres. Tests start their own Postgres container. The full suite runs under `flock -o
/tmp/flint-suite.lock`.

## Slice leads

The owner said on 2026-12-22 to push the number of top-level agents and sub-agents far up (D115). Each of these slices has a lead, a cloud
session of its own on its own VM, that has it built, reviewed by fresh agents, fixed and **landed on `main` by itself** (`ledger/LEAD.md`):

**none any more: all have landed**

- Never build, brief or review these locally, and give their paths to nobody.
- Your part: the ledger, and findings that a lead's report leaves open and nobody owns. Then the last S28, S29 and S30, one after the other, once the
  leads above are done.
- `main` now moves without you: `git pull --rebase origin main` before each landing, and build after it when code came in.
- Keep `ledger/tools/remote.sh wait <slices still out>` running in the background. It wakes you when one landed. Then read its report, write the status
  row, decisions, owner calls and release checklist from it, and take the slice out of the list above. No second review, unless the report
  itself names a doubt.
- New leads and which finding goes to which of them: the session that started them does it (bootstrap session, `877a1c82`). After a landing pull first
  and look whether it has ruled already; you do the status rows, owner calls and release checklist.
- **"handed back (progress)":** the lead stopped unfinished. `ledger/tools/remote.sh open <slice> 3` and continue it locally.
- **No push for 4 hours:** the session is taken for dead. Open what it pushed, or start afresh without a branch.
- Deleting a branch on origin is refused (403), an owner call.

## Launching

- **Agents:** `flint-builder`, `flint-reviewer`, `flint-ux-reviewer`, `flint-sweeper` (`.claude/agents/`). Where the
  harness does not list them (a session that started before they existed, or outside this folder), launch
  `general-purpose` with the same model and effort and begin the prompt with: "Read
  /home/user/flint/.claude/agents/<file>.md and follow it as your instructions." Never use `builder` or `reviewer`
  without the prefix: those belong to Typeshift.
- **Tier → `model` of the launch:** mid is what the definition names, strong is `opus`, small is `haiku`.
- **Effort → `effort` of the launch,** looked up by kind, never chosen:

  | Kind | Builder | Reviewer |
  |---|---|---|
  | mechanical | mid, low | mid, medium |
  | feature | mid, medium | mid, medium |
  | risky | strong, high | mid, high |
  | escalated defect | strong, one step above the run that made it, at most xhigh | — |
  | UX review | — | mid, low |
  | sweeper | small, low | — |

- **A wave goes out in one message:** builders up to the cap, each in its slot, and one reviewer per slice landed
  before. They run in the background and wake you when they finish. Never poll them. If your turn would end with
  nothing to wait for, you are either done or have the next wave to launch.
- **Brief** (short, points and never pastes): slice, kind, effort; slot, worktree, ports, database; owned paths and
  granted files; what runs beside it; plan sections; the order of work; accepted fixes to do first (section of
  `decisions.md`); "look hardest at"; what the app check must show; that the worker uses the trailers its own
  session's reminder prescribes.
- **Reviewer brief:** range on `main`, plan sections, rulings to check, claims to verify, "look hardest at". Never
  your opinion.

## After a hand-back

1. `ledger/tools/slice.sh check <slice> <owned prefixes>`: outside 0, dirty 0. Otherwise back to a builder.
2. Verify one claim a decision rests on: one grep or one test class. Look for leftovers: `pgrep -fc
   'Flint.dll|chrome'`, `docker ps -q | wc -l`.
3. UI slice: launch the UX reviewer in the slice's worktree and slot. `BLOCK` goes to a fresh builder with the findings.
4. `ledger/tools/slice.sh land <slice>`. "conflict": a builder rebases in the worktree. When it says "rebased clean" and
   the other slice was not independent, run the build once before pushing.
5. Ledger: the slice's status (`landed <first>..<last>, <n> tests`), Latest state, release checklist, owner calls.
   Then `ledger/tools/lock.sh refresh`, commit the ledger by pathspec, `git pull --rebase origin main`, `git push origin
   main`. The landing and its ledger entry go out in one push. A rejected push: pull with rebase, push again.
6. `ledger/tools/slice.sh close <slice> <slot>`.
7. Rule on review findings in `decisions.md`: accepted (fix, test, the slice that takes it) or rejected with the
   reason. A high finding goes to an escalation run at once, the rest to the front of the next slice that owns the
   paths.

An unfinished worker hands back with `ledger/progress/<slice>.md`: launch a fresh one in the same worktree with
"Continue from that file". Push such a branch's state only by landing it. Nothing else survives the VM, so prefer
landing a green part of a slice (mark it `landed in part`) to leaving work in a worktree when the session ends.

## Ending a session

At about 90 of your own calls, or when your context grows heavy: launch nothing new, wait for what runs, land it or
have it checkpointed and landed in part, update Latest state so that a stranger can go on, set `STATE` (`continue`;
`owner` when only owner calls are left; `done` when `docs/plan/00-cto-plan.md` §13 holds and `docs/plan/HANDOVER.md`
exists), `ledger/tools/lock.sh free`, commit, push, end. The watchdog, an hourly scheduled task, starts the next
session. The lock is refreshed with every push; when no push happened for 2 hours, push a refresh alone.

## Machine facts

- Cloud VM: 4 cores, 15 GB, no swap, disk allowance limited. Outbound traffic only through `HTTPS_PROXY`, whose
  certificate is in the system store; plain-http sites do not answer from here. Never bypass the proxy.
- `dotnet build` servers keep a `flock` alive: always `flock -o`.
- Docker Hub rate-limits this address (429). Pull the official copy and tag it: `docker pull
  public.ecr.aws/docker/library/postgres:18 && docker tag public.ecr.aws/docker/library/postgres:18 postgres:18`. When that says "Data limit exceeded", `mirror.gcr.io/library/postgres:18` has it, and `mirror.gcr.io/gogost/gost:3.3.3` the proxy
  image of `PageThroughProxyTests` (tag it `gogost/gost:3.3.3`).
- Run `scripts/dev-services.sh` from the main checkout only: elsewhere it recreates the shared SearXNG.
- Everything runs as root here, so file modes prove nothing.
- Tests and app run with `CHROME_PATH=/opt/pw-browsers/chromium` (159, as in the `Dockerfile` since S27A, D122). When the VM's version differs from
  `ARG CHROME_VERSION`, unzip that version into the scratchpad instead.

## Latest state (2026-12-23, 14:56 UTC)

- Landed and reviewed: bootstrap, plan, S01 to S27B, S28A, S28B, S28C to S28E, S29A, S29B, S30A, S28, S28F, S28G, F1 to F32. No review is open. All features of the brief are on main.
- **D137 (`decisions.md`, last section) cuts the process; it wins over this file.**
- Running since 14:55 UTC: F33 in slot 1, F34 in slot 2; since 15:15 UTC S29 in slot 3. S30 has landed; `grep -n pending: docs/plan/HANDOVER.md` lists what to fill at the end, and 20 §7 (refresh up to 5 s) is checked once F33 lands. Maxi got the overview; `HANDOFF.md` is used up and deleted. The weekly usage limit may stop workers until 2026-12-29, 21:00 UTC: then update the ledger, free the lock, end.
- **Side by side, launched again:** **F33** (opus, xhigh, slot 1), section "Review of S28" in `decisions.md`; **F34** (mid, medium, UI, slot 2),
  section "Code review of S28G". Then a reviewer for each, and a UX look at F34 before it lands.
- **Then the gate of S28,** run by the orchestrator itself on main: three whole suites in a row, green. Then S29 (also "→ S29" under "S28 landed, without its gate"), then S30.
- All lead reports on main up to S28E, F1 to F29, S29B and S30A are read into the ledger (section "Reports of the leads, read together" in
  `decisions.md`). What they left open has an owner there; the running leads were told.
- The app in this VM: started with the VM's proxy variables it gets 502 for local sites and webhooks; start it without them for such a check.
- main has no known red test. Some turn red only when the machine is overloaded (D108). The whole suite runs in one process again (16 minutes, 4.5 GB, `reports/S28F.md`): leave
  5 GB free for it, and no second one beside it.
- Before a brief, `grep -n '→ .*<slice>\|for <slice>' ledger/decisions.md`: fixes and rulings that wait for the slice. For S11 and S15 the
  open ones of the S08 review (R8) go to whichever comes first; S11 also D39, D45; S13 also D48 and R12; S15 also D46, D47, R14.
