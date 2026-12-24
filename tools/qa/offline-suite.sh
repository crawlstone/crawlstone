#!/usr/bin/env bash
# The test suite with the way out to the internet cut, while Postgres and Docker stay reachable (70 §10.1).
#   tools/qa/offline-suite.sh                             builds, then runs every test project
#   tools/qa/offline-suite.sh -class 'Crawlstone.Engine.Tests.X.*'   builds, then one project's own with xUnit's arguments
# Needs Linux, root, iptables and setpriv, and the packages restored or a network to restore them: the build runs
# before the cut. The tests run under a group of their own, and the firewall refuses that group everything but
# loopback: DNS and the loopback ports that lead out (the proxy, SearXNG) are refused too. Nothing else on the
# machine is touched, and the rules go when the script ends. A killed run leaves a chain CRAWLSTONE_OFFLINE_<pid>.
# For the gate: flock -o /tmp/crawlstone-suite.lock tools/qa/offline-suite.sh
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."

[[ $EUID -eq 0 ]] || { echo "offline-suite: needs root for the firewall rules" >&2; exit 2; }

outside_proxy=${HTTPS_PROXY:-${https_proxy:-}}
closed=(53 "${SEARXNG_PORT:-8888}")
for proxy in "${HTTPS_PROXY:-}" "${https_proxy:-}" "${HTTP_PROXY:-}" "${http_proxy:-}"; do
  if [[ $proxy =~ ^[a-z0-9]+://([^/@]*@)?(127\.0\.0\.1|localhost|\[::1\]):([0-9]+) ]]; then
    closed+=("${BASH_REMATCH[3]}")
  fi
done

dotnet build Crawlstone.slnx -v q -clp:ErrorsOnly

group=$((61000 + $$ % 1000))
chain=CRAWLSTONE_OFFLINE_$$

remove() {
  for tables in iptables ip6tables; do
    $tables -D OUTPUT -m owner --gid-owner "$group" -j "$chain" 2>/dev/null || true
    $tables -F "$chain" 2>/dev/null || true
    $tables -X "$chain" 2>/dev/null || true
  done
}
trap remove EXIT
trap 'exit 130' INT TERM

for tables in iptables ip6tables; do
  # A machine without IPv6 has no way out over it
  [[ $tables == ip6tables ]] && ! $tables -L OUTPUT -n >/dev/null 2>&1 && continue
  $tables -N "$chain"
  for port in "${closed[@]}"; do
    $tables -A "$chain" -p tcp --dport "$port" -j REJECT
    $tables -A "$chain" -p udp --dport "$port" -j REJECT
  done
  $tables -A "$chain" -o lo -j ACCEPT
  $tables -A "$chain" -j REJECT
  $tables -I OUTPUT -m owner --gid-owner "$group" -j "$chain"
done

cut() {
  env -u HTTPS_PROXY -u https_proxy -u HTTP_PROXY -u http_proxy -u ALL_PROXY -u all_proxy -u CRAWLSTONE_LIVE \
    setpriv --regid="$group" --clear-groups -- "$@"
}

# The proof that the way is cut, and that Docker is still there
if cut curl -s -m 10 -o /dev/null https://1.1.1.1; then
  echo "offline-suite: the internet answers directly, nothing was run" >&2
  exit 2
fi
if [[ -n $outside_proxy ]] && cut curl -s -m 10 -o /dev/null -x "$outside_proxy" https://example.com; then
  echo "offline-suite: the internet answers through the proxy, nothing was run" >&2
  exit 2
fi
cut docker version --format 'offline-suite: the way out is cut, Docker {{.Server.Version}} answers'

status=0
if (($#)); then
  # The project is the one the class or method is named from
  project=$(grep -oE 'Crawlstone(\.Engine|\.Ui)?\.Tests' <<<"$*" | head -1 || true)
  project=${project:-Crawlstone.Tests}
  cut "src/$project/bin/Debug/net11.0/$project" "$@" || status=$?
else
  for project in Crawlstone.Ui.Tests Crawlstone.Engine.Tests Crawlstone.Tests; do
    cut "src/$project/bin/Debug/net11.0/$project" || status=$?
  done
  # The SDK floor builds under the name of the tests it is built from
  cut src/Crawlstone.Engine.Tests.SdkFloor/bin/Debug/net11.0/Crawlstone.Engine.Tests || status=$?
fi
exit $status
