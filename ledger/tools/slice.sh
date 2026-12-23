#!/usr/bin/env bash
# Worktrees and landing for slices. Run from the main checkout on branch main. Output is a few lines on purpose.
#
#   ledger/tools/slice.sh open <slice> <slot>       create ../crawlstone-<slice> on slice/<slice>, and the slot's database
#   ledger/tools/slice.sh check <slice> <prefix>... files changed outside the prefixes, commits, dirty files
#   ledger/tools/slice.sh land <slice>              fast-forward main; rebases first when main moved
#   ledger/tools/slice.sh close <slice> <slot>      remove the landed worktree and branch, drop the slot's database
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
command=${1:-}; slice=${2:-}
[[ $command && $slice ]] || { sed -n '2,8p' "$0"; exit 64; }
readonly tree="../crawlstone-$slice" branch="slice/$slice"

sql() { docker compose -p crawlstone exec -T postgres psql -q -U crawlstone -d postgres -c "$1"; }

case $command in
  open)
    git worktree add -q -b "$branch" "$tree" main
    sql "drop database if exists crawlstone_s$3 with (force)" && sql "create database crawlstone_s$3"
    echo "$tree on $branch, database crawlstone_s$3, ports 51${3}0-51${3}9" ;;
  check)
    shift 2
    pattern="^($(IFS='|'; echo "$*")|ledger/(reports|progress)/$slice\.md)"
    outside=$(git diff --name-only "main...$branch" | grep -v -E "$pattern" || true)
    echo "outside: $(grep -c . <<<"$outside" || true)"
    [[ -n $outside ]] && head -10 <<<"$outside"
    echo "commits: $(git rev-list --count "main..$branch"), dirty: $(git -C "$tree" status --short | wc -l)" ;;
  land)
    if ! git merge --ff-only -q "$branch" 2>/dev/null; then
      if git -C "$tree" rebase -q main >/dev/null 2>&1; then echo "rebased clean"
      else git -C "$tree" rebase --abort; echo "conflict: back to a builder"; exit 1; fi
      git merge --ff-only -q "$branch"
    fi
    git log --oneline -1 ;;
  close)
    git worktree remove "$tree" && git branch -d -q "$branch"
    sql "drop database if exists crawlstone_s$3 with (force)"
    echo "closed $slice" ;;
  *) sed -n '2,8p' "$0"; exit 64 ;;
esac
