#!/usr/bin/env bash
# Slices built in cloud sessions of their own, on slice/<slice> of origin. Run from the main checkout on branch main.
#
#   ledger/tools/remote.sh status <slice>...      per slice: no branch|building|handed back|landed, last push
#   ledger/tools/remote.sh wait <slice>...        returns when one is handed back or landed, or after 110 minutes; run it in the
#                                                 background, it wakes you
#   ledger/tools/remote.sh open <slice> <slot>  ../crawlstone-<slice> on the pushed branch, and the slot's database; from
#                                                 here on slice.sh check, land and close work as for a local slice
#
# The git proxy refuses to delete a branch of origin (403): leave it, owner-calls.md lists them.
# A slice named in ledger/PAUSED has a lead that waits, whatever files its branch holds.
# Handed back means: the branch holds ledger/reports/<slice>.md or ledger/progress/<slice>.md.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
command=${1:-}
[[ $command && ${2:-} ]] || { sed -n '2,12p' "$0"; exit 64; }
shift

state() {
  local slice=$1 ref="refs/remotes/origin/slice/$1" kind
  git fetch -q origin main
  if git cat-file -e "origin/main:ledger/reports/$slice.md" 2>/dev/null; then echo "$slice: landed"; return; fi
  git fetch -q origin "+refs/heads/slice/$slice:$ref" 2>/dev/null || { echo "$slice: no branch"; return; }
  if grep -qw "$slice" ledger/PAUSED 2>/dev/null; then echo "$slice: paused, $(git log -1 --format='%h %cI' "$ref")"; return; fi
  for kind in reports progress; do
    if git cat-file -e "$ref:ledger/$kind/$slice.md" 2>/dev/null; then
      echo "$slice: handed back ($kind), $(git log -1 --format='%h %cI' "$ref")"; return
    fi
  done
  echo "$slice: building, $(git log -1 --format='%h %cI' "$ref")"
}

case $command in
  status)
    for slice in "$@"; do state "$slice"; done ;;
  wait)
    deadline=$((SECONDS + 6600))
    while ((SECONDS < deadline)); do
      result=$(for slice in "$@"; do state "$slice"; done)
      grep -qE 'handed back|landed' <<<"$result" && break
      sleep 60
    done
    echo "$result" ;;
  open)
    slice=$1 slot=$2
    git fetch -q origin "+refs/heads/slice/$slice:refs/remotes/origin/slice/$slice"
    git worktree add -q --no-track -b "slice/$slice" "../crawlstone-$slice" "origin/slice/$slice"
    docker compose -p crawlstone exec -T postgres psql -q -U crawlstone -d postgres \
      -c "drop database if exists crawlstone_s$slot with (force)" -c "create database crawlstone_s$slot"
    echo "../crawlstone-$slice on slice/$slice, database crawlstone_s$slot, ports 51${slot}0-51${slot}9" ;;
  *) sed -n '2,12p' "$0"; exit 64 ;;
esac
