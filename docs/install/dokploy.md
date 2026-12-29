---
description: Set up Postgres, SearXNG and Crawlstone as three services in Dokploy, one after the other.
---

# Dokploy

In Dokploy each part becomes a service of its own: Postgres a database, which Dokploy can back up, SearXNG an
application, and Crawlstone a compose service. These steps were tried with Dokploy 0.32.

You need Dokploy on a linux/amd64 server with 8 GB of memory for Crawlstone alone, and a domain that points to it.

> [!NOTE]
> Crawlstone is a compose service because a Dokploy application can't set a seccomp profile, which Chrome needs for its
> [sandbox](../operations.md#chromes-sandbox). An application would also start the new container beside the old one at
> each deployment, and only one Crawlstone may run at a time.

## 1. Create the project

Create a project `crawlstone`. The next steps use **Create** in it.

## 2. Postgres

1. Select **Create**, **Database**, **PostgreSQL**, with the name `postgres` and the service name
   `crawlstone-postgres`.
2. Under **Advanced**, set the image `postgres:18`, and `crawlstone` as database and as user. Take a password of
   letters and digits alone, such as one from `openssl rand -hex 32`.
3. Create it and select **Deploy**.
4. Copy **Host** and **Password** from the tab **Connection**. Dokploy adds a random ending to the name, such as
   `crawlstone-postgres-q3nzxl`.

Leave **Public access** off. For backups, add a schedule in the tab **Backups**.

## 3. SearXNG

1. Select **Create**, **Application**, with the name `searxng` and the service name `crawlstone-searxng`.
2. Under **General**, **Source**, choose **Docker image** and enter `searxng/searxng:2026.12.20-7338ddb46`.
3. In the tab **Environment**, enter these lines, with a random text of your own:

   ```bash
   SEARXNG_SECRET=<openssl rand -hex 32>
   GRANIAN_HOST=0.0.0.0
   ```

4. Under **General**, **Volumes**, select **Add volume** and **File**. The file name is `settings.yml`, the mount path
   `/etc/searxng/settings.yml`, and the content is that of
   [settings.yml](https://github.com/crawlstone/crawlstone/blob/v1.0.0-beta.1/deploy/searxng/settings.yml).
5. Select **Deploy**, and note the service name under the title, such as `crawlstone-searxng-uoo8f0`.

It needs no domain. Only Crawlstone talks to it.

## 4. Crawlstone

Create the certificate on any machine with openssl. It encrypts sessions and stored secrets, and has nothing to do with
https. The last two commands print what you need below.

```bash
password=$(openssl rand -hex 32)
openssl req -x509 -newkey rsa:3072 -noenc -days 3650 -subj "/CN=crawlstone-data-protection" -keyout key.pem -out cert.pem
openssl pkcs12 -export -inkey key.pem -in cert.pem -out crawlstone.p12 -passout "pass:$password"
shred -u key.pem cert.pem
echo "ENCRYPTION_CERTIFICATE_PASSWORD=$password"
echo "ENCRYPTION_CERTIFICATE=$(base64 -w0 crawlstone.p12)"
```

1. Select **Create**, **Compose**, with the name `crawlstone`.
2. Under **General**, **Source**, choose **Raw**, enter this and save:

   ```yaml
   services:
     crawlstone:
       image: ghcr.io/crawlstone/crawlstone:1.0.0-beta.1
       restart: unless-stopped
       init: true
       shm_size: 1gb
       security_opt:
         - seccomp=../files/seccomp.json
       mem_limit: 4g
       stop_grace_period: 45s
       env_file: .env
       environment:
         SERVER_KILLED_AFTER_SECONDS: 45
       networks:
         - dokploy-network

   networks:
     dokploy-network:
       external: true
   ```

   `dokploy-network` is the network Dokploy puts every service into. Without it, Crawlstone doesn't find Postgres.

3. Under **Volumes**, select **Add volume**. The file name is `seccomp.json`, and the content is that of
   [seccomp.json](https://raw.githubusercontent.com/crawlstone/crawlstone/v1.0.0-beta.1/deploy/chrome/seccomp.json).
4. In the tab **Environment**, enter these lines with your domain, the server's public address, the names and
   the password from the steps before, and the two lines of the certificate:

   ```bash
   SERVER_PUBLIC_URL=https://crawlstone.example.com
   FETCH_REFUSED_ADDRESSES_0=<public address of the server>
   DATABASE_CONNECTION_STRING=Host=<host of Postgres>;Database=crawlstone;Username=crawlstone;Password=<password>
   SEARXNG_BASE_URL=http://<service name of SearXNG>:8080
   SERVER_TRUSTED_NETWORKS_0=<network of Traefik>
   ENCRYPTION_CERTIFICATE=<printed above>
   ENCRYPTION_CERTIFICATE_PASSWORD=<printed above>
   ```

   If the server has an IPv6 address too, add it as `FETCH_REFUSED_ADDRESSES_1`.

   The network of Traefik is the one all services share, often `10.0.1.0/24`. This prints it on the server:

   ```bash
   docker network inspect dokploy-network -f '{{(index .IPAM.Config 0).Subnet}}'
   ```

   Every container in that network can then claim to be any visitor, and get around the limit for wrong passwords. If
   you run apps there that you don't trust, leave this line out and set `SERVER_TRUSTED_PROXIES_0` to the address of the
   container `dokploy-traefik`. It can change when that container is created again.

5. Select **Deploy**. The container turns healthy within a minute. If it doesn't, the tab **Logs** names the setting
   that is wrong or missing.

> [!WARNING]
> Keep a copy of the certificate and its password somewhere safe, apart from your database backups. Nobody can read the
> stored secrets without them.

## 5. Create the admin

Do this before you add the domain, because the first visitor of a new Crawlstone may create the admin account. Open the
terminal of the container `crawlstone` in the tab **Containers**, and run:

```bash
dotnet Crawlstone.dll reset-admin | grep -E '^(Username|Password):'
```

## 6. Add the domain

Under **General**, **Networking**, select **Add domain**: the service `crawlstone`, your host, the container port `8080`,
and **HTTPS** on with a Let's Encrypt certificate. Then select **Deploy** again, since Dokploy applies a domain only with
a deployment.

Open `https://<domain>`, sign in, and go on with the [first steps](first-steps.md).

## Upgrade, or change a setting

- **A setting:** change it in the tab **Environment**, save, and select **Deploy**.
- **A new version:** back up the database, then change the version of the `image` and select **Deploy**. Compare
  `seccomp.json` and `settings.yml` with those of the new version, which change rarely.

Everything else is under [Operations](../operations.md). Run its commands for a container in Dokploy's terminal.

## If something doesn't work

| You see | Do |
|---|---|
| The container restarts, and the log says that the database can't be reached | Check the host in `DATABASE_CONNECTION_STRING`, with its random ending |
| The sign-in fails, or a redirect goes to `http://` | `SERVER_TRUSTED_NETWORKS_0` isn't the network of `dokploy-network` |
| Every search fails | Check `SEARXNG_BASE_URL`, and that SearXNG got its `settings.yml` |
| `/health/ready` says `Degraded` | Chrome runs without its [sandbox](../operations.md#chromes-sandbox). Check the file `seccomp.json` |
