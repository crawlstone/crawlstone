---
description: Set up Crawlstone's containers one by one with plain Docker, and see what every option is for.
---

# Container by container

This guide sets up the containers one by one, with `docker run`. Take it if you want to know what every part does, or if you
put the parts into a platform of your own. The [installer](../self-hosting.md) does the same in one command.

You need a linux/amd64 server with 8 GB of memory, Docker, and a domain that points to the server.

| Container | What it does | Who reaches it | What it keeps |
|---|---|---|---|
| `crawlstone` | API, dashboard, jobs and Chrome | your reverse proxy, port 8080 | nothing |
| `postgres` | stores pages, jobs, keys and settings | `crawlstone`, port 5432 | the volume `crawlstone-postgres` |
| `searxng` | searches the web | `crawlstone`, port 8080 | nothing |
| a reverse proxy | https | everybody, ports 80 and 443 | its certificates |

Run all commands in one folder and in one shell, since later steps use the variables of earlier ones.

## 1. Make a folder and a network

```bash
mkdir crawlstone && cd crawlstone
version=1.0.0-beta.1
docker network create --subnet 172.30.80.0/24 crawlstone
```

In a network of their own the containers find each other by name, and nobody else reaches the database. The fixed range
lets Crawlstone recognize your reverse proxy later. If your server uses it already, take another one here and in step 5.

## 2. Create the secrets

```bash
umask 077
postgres_password=$(openssl rand -hex 32)
certificate_password=$(openssl rand -hex 32)

openssl req -x509 -newkey rsa:3072 -noenc -days 3650 -subj "/CN=crawlstone-data-protection" -keyout key.pem -out cert.pem
openssl pkcs12 -export -inkey key.pem -in cert.pem -out crawlstone.p12 -passout "pass:$certificate_password"
shred -u key.pem cert.pem
```

The certificate has nothing to do with https. It encrypts sessions and every secret you enter in the dashboard, so its
end date doesn't matter.

## 3. Start Postgres

```bash
docker run -d --name crawlstone-postgres \
  --network crawlstone --network-alias postgres \
  --restart unless-stopped \
  -e POSTGRES_DB=crawlstone \
  -e POSTGRES_USER=crawlstone \
  -e POSTGRES_PASSWORD="$postgres_password" \
  -v crawlstone-postgres:/var/lib/postgresql \
  postgres:18
```

- **The volume** holds everything Crawlstone stores. Postgres 18 wants it at `/var/lib/postgresql`, older versions at
  `/var/lib/postgresql/data`.
- **The password** counts only when the volume is first created.
- **No port is published.** Crawlstone reaches Postgres through the network, and nobody else has to.

Check it:

```bash
docker exec crawlstone-postgres sh -c \
  'until pg_isready -q -h 127.0.0.1 -U crawlstone; do sleep 1; done; echo ready'
```

## 4. Start SearXNG

SearXNG needs the settings file of your version. Without it, SearXNG refuses to answer in JSON and every search fails.

```bash
curl -fsSLO "https://raw.githubusercontent.com/crawlstone/crawlstone/v$version/deploy/searxng/settings.yml"
chmod 644 settings.yml

docker run -d --name crawlstone-searxng \
  --network crawlstone --network-alias searxng \
  --restart unless-stopped \
  -e SEARXNG_SECRET="$(openssl rand -hex 32)" \
  -e GRANIAN_HOST=0.0.0.0 \
  -v "$PWD/settings.yml:/etc/searxng/settings.yml:ro" \
  searxng/searxng:2026.12.20-7338ddb46
```

- **`chmod 644`**, because SearXNG runs as a user of its own and has to read the file.
- **`GRANIAN_HOST`** makes it answer other containers over IPv4.

You can leave SearXNG out if you have a key for Brave or Serper. Then add `SEARXNG_BASE_URL=` and that key to the file
in the next step.

## 5. Start Crawlstone

Put the settings into a file, with your own domain and the server's public address:

```bash
cat > crawlstone.env <<EOF
SERVER_PUBLIC_URL=https://crawlstone.example.com
FETCH_REFUSED_ADDRESSES_0=203.0.113.7
DATABASE_CONNECTION_STRING=Host=postgres;Database=crawlstone;Username=crawlstone;Password=$postgres_password
SEARXNG_BASE_URL=http://searxng:8080
SERVER_TRUSTED_NETWORKS_0=172.30.80.0/24
SERVER_KILLED_AFTER_SECONDS=45
ENCRYPTION_CERTIFICATE=$(base64 -w0 crawlstone.p12)
ENCRYPTION_CERTIFICATE_PASSWORD=$certificate_password
EOF
```

If the server has an IPv6 address too, add it as `FETCH_REFUSED_ADDRESSES_1`.

`docker run` takes each value as it stands, so don't put quotes around one. [Configuration](../configuration.md) lists
everything else you can add.

> [!WARNING]
> Keep a copy of `crawlstone.env` somewhere safe, apart from your database backups. Nobody can read the stored secrets
> without the certificate in it.

Then start Crawlstone:

```bash
curl -fsSLO "https://raw.githubusercontent.com/crawlstone/crawlstone/v$version/deploy/chrome/seccomp.json"

docker run -d --name crawlstone \
  --network crawlstone \
  --restart unless-stopped \
  --init \
  --shm-size 1g \
  --security-opt seccomp=seccomp.json \
  --memory 4g \
  --stop-timeout 45 \
  --env-file crawlstone.env \
  -p 127.0.0.1:8080:8080 \
  "ghcr.io/crawlstone/crawlstone:$version"
```

| Option | Without it |
|---|---|
| `--init` | processes that Chrome leaves behind pile up |
| `--shm-size 1g` | Chrome gets 64 MB of shared memory, and tabs with large pages crash |
| `--security-opt seccomp=…` | Chrome runs without its [sandbox](../operations.md#chromes-sandbox) |
| `--memory 4g` | Crawlstone can take all of the server's memory. `4g` is the minimum, see [Memory](../operations.md#memory) |
| `--stop-timeout 45` | Docker kills Crawlstone after 10 seconds, in the middle of running pages. `SERVER_KILLED_AFTER_SECONDS` tells Crawlstone the same number |
| `127.0.0.1:` | the port is open to the internet, without https |

Docker Hub has the same image as `crawlstone/crawlstone`. Crawlstone creates its tables when it starts, which takes a few
seconds. Check it:

```bash
curl -s --retry 30 --retry-delay 1 --retry-all-errors http://127.0.0.1:8080/health/ready
```

It answers `Healthy`. If it doesn't, the log names the setting that is wrong or missing:

```bash
docker logs crawlstone 2>&1 | grep -e 'Hosting failed to start' -e 'Unhandled exception'
```

## 6. Create the admin

```bash
docker exec crawlstone dotnet Crawlstone.dll reset-admin | grep -E '^(Username|Password):'
```

It prints a username and a password. Do this before anybody can open your domain, because the first visitor of a new
Crawlstone may create the admin account.

## 7. Put it behind https

You can only sign in over https. Caddy gets the certificate by itself, if the ports 80 and 443 are free:

```bash
docker run -d --name crawlstone-caddy \
  --network crawlstone \
  --restart unless-stopped \
  -p 80:80 -p 443:443 \
  -v crawlstone-caddy:/data \
  caddy:2 caddy reverse-proxy --from crawlstone.example.com --to crawlstone:8080
```

If you already have nginx, Traefik or another proxy, [connect that one](reverse-proxy.md) instead.

Open `https://<domain>`, sign in, and go on with the [first steps](first-steps.md).

## Run it from day to day

[Operations](../operations.md) explains upgrades, backups and memory with the commands of Docker Compose. These are the
same ones for plain Docker.

### Back up and restore

```bash
docker exec crawlstone-postgres pg_dump -U crawlstone -Fc crawlstone > crawlstone.dump
docker exec -i crawlstone-postgres pg_restore -l < crawlstone.dump | grep -c 'TABLE DATA'    # above 30
```

The second command checks that the file is whole. Run it before you restore too, because this deletes the database
first:

```bash
docker stop crawlstone
docker exec -i crawlstone-postgres sh -c \
  'dropdb -U crawlstone --force crawlstone && createdb -U crawlstone crawlstone && pg_restore -U crawlstone -d crawlstone --exit-on-error' < crawlstone.dump
docker start crawlstone
```

### Upgrade, or change a setting

Docker reads `crawlstone.env` only when it creates a container. So after a change there, and for a new version, remove
the container and start it again. Nothing is lost, since all data is in Postgres.

1. Back up the database.
2. Go to the folder and name the version, also if it stays the same:

   ```bash
   cd crawlstone
   version=1.0.0-beta.1
   ```

3. For a new version, download `settings.yml` and `seccomp.json` again with the `curl` commands of steps 4 and 5. Then
   run `docker restart crawlstone-searxng`.
4. Run `docker stop crawlstone && docker rm crawlstone`, and then only the `docker run` of step 5.

> [!WARNING]
> Don't repeat the `cat > crawlstone.env` of step 5. In a new shell it overwrites your password and certificate with
> nothing. Change the file in an editor.

### Remove it

This deletes the containers and all data:

```bash
docker rm -f crawlstone-caddy crawlstone crawlstone-searxng crawlstone-postgres
docker volume rm crawlstone-caddy crawlstone-postgres
docker network rm crawlstone
```

## With your own Postgres

Point `DATABASE_CONNECTION_STRING` at it and skip step 3. Crawlstone needs an empty database, and a user that owns it.
It is only tested with Postgres 18. Connect directly, not through a pooler in transaction mode. For a server that asks
for TLS, add `;SSL Mode=Require` to the connection string.
