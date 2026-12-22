#!/usr/bin/env bash
# A slice lead lands its own slice on main (ledger/LEAD.md). Run in the checkout of branch slice/<slice>.
#
#   ledger/tools/land.sh rebase <slice>    puts the slice's commits on top of origin/main, on the branch land/<slice>,
#                                          which stays local: slice/<slice> on origin is never force-pushed
#   ledger/tools/land.sh push <slice>      pushes land/<slice> to main, or says that main moved
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
command=${1:-}; slice=${2:-}
[[ $command && $slice ]] || { sed -n '2,7p' "$0"; exit 64; }
readonly branch="land/$slice"
[[ -z $(git status --short --untracked-files=no) ]] || { echo "commit first"; exit 2; }
git fetch -q origin main

case $command in
  rebase)
    [[ $(git branch --show-current) == "$branch" ]] || git checkout -q -B "$branch"
    git rebase -q origin/main || { echo "conflict: solve it, then git rebase --continue"; exit 1; }
    echo "$(git rev-list --count origin/main..HEAD) commits on $(git rev-parse --short origin/main)" ;;
  push)
    [[ $(git branch --show-current) == "$branch" ]] || { echo "rebase first"; exit 2; }
    [[ -n $(git ls-files "ledger/reports/$slice.md" "ledger/reports/$slice-[0-9].md") ]] || { echo "no report"; exit 2; }
    if ! git merge-base --is-ancestor origin/main HEAD; then
      echo "main moved, rebase again. Changed there:"
      git diff --name-only "HEAD...origin/main" | cut -d/ -f1-4 | sort | uniq -c
      exit 1
    fi
    git push -q origin HEAD:main || { echo "main moved while pushing: run rebase again"; exit 1; }
    echo "landed $(git rev-parse --short HEAD)" ;;
  *) sed -n '2,7p' "$0"; exit 64 ;;
esac
