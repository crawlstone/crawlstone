#!/bin/sh
# Installs Crawlstone into ./crawlstone and starts it, see docs/self-hosting.md
#   install.sh [--no-proxy] <domain>
set -eu
umask 022

# Compose prefers the caller's variables to those in .env
unset COMPOSE_FILE COMPOSE_PROFILES COMPOSE_ENV_FILES CRAWLSTONE_DOMAIN POSTGRES_PASSWORD SEARXNG_SECRET

# A full version, since the files come from its Git tag. The release sets the default
version=${CRAWLSTONE_VERSION:-1.0.0}
source=${CRAWLSTONE_SOURCE:-https://raw.githubusercontent.com/crawlstone/crawlstone/v$version/deploy}
project=${COMPOSE_PROJECT_NAME:-crawlstone-server}
folder=$PWD/crawlstone
undo=

say() { printf '%s\n' "$@"; }
fail() { say "Error: $*" >&2; exit 1; }

explain_exit() {
    [ -z "$undo" ] || say "" "Crawlstone was not installed completely. To start over, run: $undo" >&2
}

check_server() {
    [ "$(uname -s)-$(uname -m)" = Linux-x86_64 ] || fail "Crawlstone needs Linux on an Intel or AMD processor."

    for tool in docker curl openssl; do
        command -v "$tool" >/dev/null || fail "$tool is missing. Install it and run this again."
    done

    docker info >/dev/null 2>&1 || fail "Docker doesn't answer. Start it, or run this as a user who may use it."
    docker compose version >/dev/null 2>&1 || fail "Docker Compose is missing. Install Docker's compose plugin."

    # A second one would take over the containers of the first and lock it out of its database
    [ ! -e "$folder" ] || fail "There is a folder $folder already."
    found=$(docker volume ls -q --filter "label=com.docker.compose.project=$project")
    [ -z "$found" ] || fail "Crawlstone is installed on this server already. Its data is in the volumes:" $found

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

# The container doesn't see the server's own public addresses, so its settings name them. Prints one per line
find_addresses() {
    byte='(25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9])'

    {
        ip -o addr show scope global 2>/dev/null | awk '{ sub("/.*", "", $4); print $4 }'
        echo "$(curl -4 -fsS --max-time 5 https://api.ipify.org 2>/dev/null)"
        echo "$(curl -6 -fsS --max-time 5 https://api6.ipify.org 2>/dev/null)"
    } | grep -E "^($byte(\.$byte){3}|[23][0-9a-f]{3}:[0-9a-f:]+)$" |
        grep -Ev '^(10|127|169\.254|172\.(1[6-9]|2[0-9]|3[01])|192\.168|100\.(6[4-9]|[7-9][0-9]|1[01][0-9]|12[0-7]))\.' |
        sort -u
}

# Every step says what happens when it fails, since the caller's `||` switches `set -e` off in here
write_settings() (
    umask 077
    keys=$(mktemp -d) || exit 1
    trap 'rm -rf "$keys"' EXIT
    trap 'exit 130' INT TERM HUP

    postgres=$(openssl rand -hex 32) || exit 1
    searxng=$(openssl rand -hex 32) || exit 1
    password=$(openssl rand -hex 32) || exit 1

    openssl req -x509 -newkey rsa:3072 -nodes -days 3650 -subj "/CN=crawlstone-data-protection" \
        -keyout "$keys/key.pem" -out "$keys/cert.pem" 2>/dev/null || exit 1
    P12_PASSWORD=$password openssl pkcs12 -export -inkey "$keys/key.pem" -in "$keys/cert.pem" \
        -out "$keys/both.p12" -passout env:P12_PASSWORD || exit 1

    {
        say "CRAWLSTONE_VERSION=$version" "CRAWLSTONE_DOMAIN=$domain" "SERVER_PUBLIC_URL=https://$domain"
        say "POSTGRES_PASSWORD=$postgres" "SEARXNG_SECRET=$searxng"
        say "ENCRYPTION_CERTIFICATE=$(base64 < "$keys/both.p12" | tr -d '\n')" "ENCRYPTION_CERTIFICATE_PASSWORD=$password"
        index=0
        for address in $addresses; do
            say "FETCH_REFUSED_ADDRESSES_$index=$address"
            index=$((index + 1))
        done
        [ -z "${CRAWLSTONE_PORT:-}" ] || say "CRAWLSTONE_PORT=$CRAWLSTONE_PORT"
        [ -z "${CRAWLSTONE_MEMORY:-}" ] || say "CRAWLSTONE_MEMORY=$CRAWLSTONE_MEMORY"
        [ -z "${COMPOSE_PROJECT_NAME:-}" ] || say "COMPOSE_PROJECT_NAME=$COMPOSE_PROJECT_NAME"
    } > .env.new || exit 1

    mv .env.new .env
)

# The first visitor would become the admin, so there is one before anybody can visit
create_admin() {
    output=$(docker compose exec -T crawlstone dotnet Crawlstone.dll reset-admin </dev/null 2>&1) ||
        { say "$output" >&2; return 1; }
    login=$(say "$output" | grep -E '^(Username|Password): ')
}

say_next_steps() {
    say "Then check that Chrome runs in its sandbox and go through the other first steps:" \
        "https://docs.crawlstone.com/install/first-steps"
}

main() {
    proxy=yes
    [ "${1:-}" != --no-proxy ] || { proxy=no; shift; }
    [ $# -le 1 ] || fail "Too many arguments. Usage: install.sh [--no-proxy] <domain>"

    domain=${1:-}
    say "$domain" | grep -Eq '^[A-Za-z0-9]([A-Za-z0-9.-]*[A-Za-z0-9])?$' ||
        fail "Name the domain, such as crawlstone.example.com, without https://"

    check_server
    trap explain_exit EXIT
    trap 'exit 130' INT TERM HUP

    undo="rm -r '$folder'"
    download_files
    addresses=$(find_addresses) || addresses=
    write_settings || fail "Couldn't create the certificate and the passwords."

    say "Downloading Crawlstone $version ..."
    docker compose pull --policy missing </dev/null || fail "Couldn't download the images."

    say "Starting ..."
    undo="cd '$folder' && docker compose down -v && cd .. && rm -r '$folder'"
    docker compose up -d --no-build --wait </dev/null || fail "Crawlstone didn't start. See: docker compose logs crawlstone"
    create_admin || fail "Couldn't create the admin."
    undo=

    say "" "Crawlstone runs in $folder. Sign in with this account, and change the password under Account:"
    say "" "$login" ""
    say "Keep a copy of $folder/.env in a safe place. Without it, nobody can read the stored secrets."
    case $addresses in
        *.*) ;;
        *) say "" "Warning: couldn't find this server's public IPv4 address. If it has one, add it to .env under the next" \
            "free number of FETCH_REFUSED_ADDRESSES_, which starts at 0, and run: docker compose up -d" ;;
    esac

    if [ "$proxy" = no ]; then
        say "Now forward https://$domain to http://127.0.0.1:${CRAWLSTONE_PORT:-8080}."
        say_next_steps
        return
    fi

    echo COMPOSE_PROFILES=caddy >> .env
    docker compose up -d --no-build --wait </dev/null ||
        fail "Caddy didn't start. Free the ports 80 and 443 and run: cd '$folder' && docker compose up -d --wait" \
            "To use a proxy of your own instead, remove COMPOSE_PROFILES from .env."
    say "Open https://$domain. The first visit can take a minute, until the certificate is there."
    say_next_steps
}

# On the last line, so that a download that breaks off runs nothing
main "$@"
