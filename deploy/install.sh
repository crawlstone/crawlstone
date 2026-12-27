#!/bin/sh
# Installs Crawlstone into ./crawlstone and starts it, see docs/self-hosting.md
#   install.sh [--no-proxy] <domain>
set -eu

version=${CRAWLSTONE_VERSION:-1.0.0}
source=${CRAWLSTONE_SOURCE:-https://raw.githubusercontent.com/crawlstone/crawlstone/v$version/deploy}
folder=crawlstone

say() { printf '%s\n' "$@"; }
fail() { printf 'Error: %s\n' "$*" >&2; exit 1; }
secret() { openssl rand -hex 32; }

check_server() {
    [ "$(uname -s)-$(uname -m)" = Linux-x86_64 ] || fail "Crawlstone needs Linux on an Intel or AMD processor."

    for tool in docker curl openssl; do
        command -v "$tool" >/dev/null || fail "$tool is missing. Install it and run this again."
    done

    docker info >/dev/null 2>&1 || fail "Docker doesn't answer. Start it, or run this as a user who may use it."
    docker compose version >/dev/null 2>&1 || fail "Docker Compose is missing. Install Docker's compose plugin."

    memory=$(awk '/^MemTotal/ { print int($2 / 1024 / 1024) }' /proc/meminfo)
    [ "$memory" -ge 7 ] || say "Warning: this server has less than the 8 GB of memory that Crawlstone needs."
}

download_files() {
    mkdir -p "$folder/chrome" "$folder/searxng"
    cd "$folder"

    for file in compose.yml chrome/seccomp.json searxng/settings.yml; do
        curl -fsSL "$source/$file" -o "$file" || fail "Couldn't download $source/$file"
    done
}

# Only .env holds the certificate, so it is written whole or not at all
write_settings() (
    umask 077
    keys=$(mktemp -d)
    trap 'rm -rf "$keys"' EXIT
    password=$(secret)

    openssl req -x509 -newkey rsa:3072 -nodes -days 3650 -subj "/CN=crawlstone-data-protection" \
        -keyout "$keys/key.pem" -out "$keys/cert.pem" 2>/dev/null &&
    openssl pkcs12 -export -inkey "$keys/key.pem" -in "$keys/cert.pem" -out "$keys/both.p12" -passout "pass:$password" ||
        exit 1

    cat > "$keys/env" <<EOF
CRAWLSTONE_VERSION=$version
CRAWLSTONE_DOMAIN=$domain
SERVER_PUBLIC_URL=https://$domain
POSTGRES_PASSWORD=$(secret)
SEARXNG_SECRET=$(secret)
ENCRYPTION_CERTIFICATE=$(base64 < "$keys/both.p12" | tr -d '\n')
ENCRYPTION_CERTIFICATE_PASSWORD=$password
EOF
    mv "$keys/env" .env
)

# The first visitor would become the admin, so there is one before anybody can visit
create_admin() {
    docker compose exec -T crawlstone dotnet Crawlstone.dll reset-admin </dev/null > admin.log 2>&1 ||
        { cat admin.log >&2; rm admin.log; return 1; }
    login=$(grep -E '^(Username|Password): ' admin.log)
    rm admin.log
}

main() {
    proxy=yes
    [ "${1:-}" != --no-proxy ] || { proxy=no; shift; }

    domain=${1:-}
    printf '%s' "$domain" | grep -Eq '^[A-Za-z0-9]([A-Za-z0-9.-]*[A-Za-z0-9])?$' ||
        fail "Name the domain, such as crawlstone.example.com, without https://"

    [ ! -e "$folder" ] || fail "There is a folder $folder here already. To upgrade, see the docs on operations."

    check_server
    trap 'say "Crawlstone was not installed completely. To start over, run: cd $PWD && docker compose down -v, then remove the folder."' EXIT

    download_files
    write_settings || fail "Couldn't create the certificate and the passwords."

    say "Downloading Crawlstone $version ..."
    docker compose pull --policy missing </dev/null || fail "Couldn't download the images."

    say "Starting ..."
    docker compose up -d --no-build --wait </dev/null || fail "Crawlstone didn't start. See: docker compose logs crawlstone"
    create_admin || fail "Couldn't create the admin."
    trap - EXIT

    say "" "Crawlstone runs in $PWD. Sign in with this account, and change the password under Account:"
    say "" "$login" ""

    if [ "$proxy" = no ]; then
        say "Now forward https://$domain to http://127.0.0.1:${CRAWLSTONE_PORT:-8080}."
    else
        echo COMPOSE_PROFILES=caddy >> .env
        docker compose up -d --no-build --wait </dev/null ||
            fail "Caddy didn't start. Ports 80 and 443 must be free, or use a proxy of your own and remove COMPOSE_PROFILES from .env."
        say "Open https://$domain. The first visit can take a minute, until the certificate is there."
    fi

    say "Keep a copy of $PWD/.env in a safe place. Without it, nobody can read the stored secrets."
}

# On the last line, so that a download that breaks off runs nothing
main "$@"
