#!/usr/bin/env bash
# Runs deploy/install.sh in an empty folder with an image built from this checkout, checks the result and removes it.
# Needs the ports 80, 443 and 18080.
#   ./build.sh CheckInstall
set -uo pipefail
repository=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
work=$(mktemp -d)
export COMPOSE_PROJECT_NAME=crawlstone-install-check CRAWLSTONE_PORT=18080 CRAWLSTONE_VERSION=0.0.0-check
export CRAWLSTONE_SOURCE=file://$repository/deploy
trap 'cd "$work/crawlstone" && docker compose --profile caddy down -v >/dev/null 2>&1; rm -rf "$work"' EXIT
failed=0

check() { # <name> <expected> <actual>
    if [[ $3 == *"$2"* ]]; then echo "ok   $1"; else echo "FAIL $1: $3"; failed=1; fi
}
install() { sh -s -- "$@" < "$repository/deploy/install.sh" 2>&1; }
status() { curl -sk -o /dev/null -w '%{http_code} %{redirect_url}' --retry 5 --retry-all-errors "$@"; }

cd "$work"
check "refuses an address for a domain" "Name the domain" "$(install https://example.com)"
check "refuses no domain" "Name the domain" "$(install)"
check "refuses an option behind the domain" "Too many arguments" "$(install localhost --no-proxy)"
check "leaves nothing behind then" "[]" "[$(ls)]"

mkdir bin && printf '#!/bin/sh\nexit 1\n' > bin/openssl && chmod +x bin/openssl
check "stops without a certificate" "Couldn't create the certificate" "$(PATH=$work/bin:$PATH install localhost)"
check "writes no settings then" "no" "$([[ -e crawlstone/.env ]] && echo yes || echo no)"
rm -r bin crawlstone

# An address of the server that only its network interfaces know, and one that is nobody's concern
mkdir bin && printf '#!/bin/sh\necho "2: eth0 inet 45.33.32.1/24"\necho "3: br0 inet 172.18.0.1/16"\n' > bin/ip
chmod +x bin/ip

# What the caller has exported must not reach compose
output=$(umask 077; COMPOSE_PROFILES=other COMPOSE_FILE=/none.yml POSTGRES_PASSWORD=leaked PATH=$work/bin:$PATH install localhost)
check "prints the login" "Password: " "$output"
check "points to the sandbox's check" "sandbox" "$output"
check "refuses the server's public address" "=45.33.32.1" "$(grep FETCH_REFUSED_ADDRESSES_ crawlstone/.env)"
check "names no private address there" "0" "$(grep -c =172.18.0.1 crawlstone/.env)"
check "answers over https" "302 https://localhost/sign-in" "$(status https://localhost/)"
check "lets no visitor create an admin" "302 https://localhost/sign-in" "$(status https://localhost/setup)"
check "is healthy" "Healthy" "$(curl -sk https://localhost/health/ready)"
check "starts Chrome in its sandbox" "<p>ok" "$(cd crawlstone && docker compose exec -T crawlstone \
    sh -c '"$CHROME_PATH" --headless --dump-dom "data:text/html,<p>ok"' 2>&1)"
check "asks for a key" "401" "$(status -X POST https://localhost/api/v1/scrape)"
check "ignores the caller's password" "0" "$(grep -c leaked crawlstone/.env)"
check "lets SearXNG read its settings" "644" "$(stat -c %a crawlstone/searxng/settings.yml)"
check "leaves no password in a file" "[]" "[$(grep -rl "$(sed -n 's/^Password: //p' <<< "$output")" crawlstone)]"
check "keeps the settings private" "600" "$(stat -c %a crawlstone/.env)"

before=$(cat crawlstone/.env)
check "refuses a second run" "already" "$(install localhost)"
check "refuses one from another folder" "installed on this server already" "$(mkdir other && cd other && install localhost)"
check "still answers then" "Healthy" "$(curl -sk https://localhost/health/ready)"
check "keeps the settings then" "$before" "$(cat crawlstone/.env)"
[[ $failed == 0 ]] || echo "$output"
exit $failed
