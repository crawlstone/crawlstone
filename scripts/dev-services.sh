#!/usr/bin/env bash
# Starts what the tests and the app need: the Docker daemon where it isn't running, then Postgres and SearXNG.
# Safe to run again at any time; it changes nothing that already runs.
#
#   scripts/dev-services.sh          start the services and wait until they are healthy
#   scripts/dev-services.sh down     stop them; the database stays in its volume
#
# Behind an https proxy on the loopback interface, as in Claude Code's cloud VM, a container reaches neither the
# proxy nor trusts its certificate. SearXNG then runs on the host's network with both set, through files this script
# writes to .context/.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

readonly docker_log=/var/log/dockerd.log
readonly docker_wait=60
readonly generated="$PWD/.context/dev-services"

mkdir -p "$generated"

# Two sessions starting at once would race for the daemon and the containers
exec 9>"$generated/lock"
flock 9

fail() {
  echo "dev services: $1" >&2
  exit 1
}

docker_answers() {
  timeout 5 docker info >/dev/null 2>&1
}

# dockerd refuses to start while the pid in its file is alive, and after a reboot any process may have that pid
remove_stale_pid_file() {
  local file=$1 owner=$2 pid
  [[ -f $file ]] || return 0
  pid=$(<"$file")
  [[ $(cat "/proc/$pid/comm" 2>/dev/null) == "$owner" ]] || rm -f "$file"
}

# The daemon outlives this shell, so it gets what it needs to pull images and none of the session's tokens
start_docker() {
  command -v dockerd >/dev/null || fail "Docker isn't running and there is no dockerd to start"
  [[ $EUID -eq 0 ]] || fail "Docker isn't running; start it, or run this script as root"

  remove_stale_pid_file /var/run/docker.pid dockerd
  remove_stale_pid_file /var/run/docker/containerd/containerd.pid containerd

  local environment=() name
  for name in PATH HOME HTTPS_PROXY https_proxy NO_PROXY no_proxy SSL_CERT_FILE; do
    [[ -n ${!name:-} ]] && environment+=("$name=${!name}")
  done

  env -i "${environment[@]}" setsid dockerd >>"$docker_log" 2>&1 </dev/null 9>&- &

  local deadline=$((SECONDS + docker_wait))
  until docker_answers; do
    ((SECONDS < deadline)) || fail "dockerd gave no answer within $docker_wait s, see $docker_log"
    sleep 0.5
  done
}

is_behind_loopback_proxy() {
  [[ ${HTTPS_PROXY:-} =~ ^https?://(127\.0\.0\.1|localhost)[:/] ]]
}

# SearXNG on the host's network, sending its requests through the proxy and trusting the certificate bundle it uses
write_proxy_override() {
  local port=${SEARXNG_PORT:-8888}
  local certificates=${SSL_CERT_FILE:-/etc/ssl/certs/ca-certificates.crt}

  {
    cat deploy/searxng/settings.yml
    printf '\noutgoing:\n  proxies:\n    all://:\n      - %s\n' "$HTTPS_PROXY"
  } >"$generated/searxng.yml"
  # settings.yml ends in an `outgoing` block of its own, and YAML would let the second key replace it
  sed -i '0,/^outgoing:$/!{/^outgoing:$/d}' "$generated/searxng.yml"

  cat >"$generated/compose.yml" <<YAML
services:
  searxng:
    network_mode: host
    ports: !reset []
    environment:
      GRANIAN_HOST: 127.0.0.1
      GRANIAN_PORT: "$port"
      SEARXNG_PORT: "$port"
      SSL_CERT_FILE: /certificates.crt
    volumes: !override
      - $generated/searxng.yml:/etc/searxng/settings.yml:ro
      - $certificates:/certificates.crt:ro
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:$port/healthz"]
YAML
}

docker_answers || start_docker

files=(-f docker-compose.yml)
if is_behind_loopback_proxy; then
  write_proxy_override
  files+=(-f "$generated/compose.yml")
fi

if [[ ${1:-} == down ]]; then
  docker compose "${files[@]}" down 9>&-
  exit 0
fi

docker compose "${files[@]}" up -d --wait postgres searxng 9>&-
echo "dev services: Postgres on 127.0.0.1:${POSTGRES_PORT:-5432}, SearXNG on 127.0.0.1:${SEARXNG_PORT:-8888}"
