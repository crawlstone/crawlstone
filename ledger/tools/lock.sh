#!/usr/bin/env bash
# The orchestrator lock on origin/main. Run from the main checkout, on branch main, with a clean tree.
#
#   ledger/tools/lock.sh status          print the holder, its age in minutes and free|held|stale
#   ledger/tools/lock.sh take            take it when free or stale; prints "taken <id>", or "held" with exit code 1
#   ledger/tools/lock.sh refresh         renew the time in the file; it goes out with the next ledger push
#   ledger/tools/lock.sh free            write "free" into the file; push it with the last ledger commit
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
readonly file=ledger/LOCK stale_minutes=240 own=.context/lock-id

state() {
  local id time age
  read -r id time <"$file" || true
  [[ $id == free ]] && { echo "free"; return; }
  age=$((($(date -u +%s) - $(date -u -d "$time" +%s)) / 60))
  ((age >= stale_minutes)) && echo "stale $id $age" || echo "held $id $age"
}
write() { echo "$1 $(date -u +%Y-%m-%dT%H:%M:%SZ)" >"$file"; }

case ${1:-status} in
  status) state ;;
  take)
    [[ -z $(git status --short) ]] || { echo "commit or inspect the working tree first"; exit 2; }
    git pull -q --rebase origin main
    [[ $(state) == held* ]] && { echo "held"; exit 1; }
    id=$(openssl rand -hex 4)
    mkdir -p .context && echo "$id" >"$own"
    write "$id"
    git commit -q -m "Updated ledger/LOCK, an orchestrator session took over" -- "$file"
    if git push -q origin HEAD:main 2>/dev/null; then echo "taken $id"; exit 0; fi
    # Someone pushed first: drop only the lock commit made above, then look again
    git reset -q --hard HEAD~1
    git pull -q --rebase origin main
    [[ $(state) == held* ]] && { echo "held"; exit 1; }
    echo "push rejected while the lock is free: run take again"; exit 2 ;;
  refresh)
    read -r id _ <"$file"
    [[ -f $own && $id == "$(<"$own")" ]] || { echo "not ours: $id"; exit 1; }
    write "$id" && echo "refreshed $id" ;;
  free) echo free >"$file" && echo "freed" ;;
  *) sed -n '2,8p' "$0"; exit 64 ;;
esac
