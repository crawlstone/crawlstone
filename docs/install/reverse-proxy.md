---
description: Put Crawlstone behind Caddy, nginx or Traefik with https, WebSockets and the right client addresses.
---

# Reverse proxy

You can only sign in to Crawlstone over https, which a reverse proxy in front of it provides. Any proxy will do, as long
as it does four things:

- It sends **`X-Forwarded-Proto`** and **`X-Forwarded-For`**. Without the first, Crawlstone takes a request for plain
  http and the sign-in fails.
- It passes the **`Host`** header on. Redirects and links to screenshots are made from it.
- It lets **WebSockets** through. The dashboard runs over one.
- It waits long enough. A request may take up to 5 minutes, and many proxies give up after one.

## Tell Crawlstone which proxy to trust

Crawlstone believes these headers only from a network it knows, because anybody could send them. All guides here trust
the network of the containers, `172.30.80.0/24`. So the question is where your proxy connects from:

| Your proxy runs | It connects to | Trust |
|---|---|---|
| on the server itself | `127.0.0.1:8080` | nothing more to do |
| in a container | `crawlstone:8080`, once it is in Crawlstone's network | nothing more to do |
| on another machine | the server's private address | its address, as `SERVER_TRUSTED_PROXIES_0` |

To put a container into Crawlstone's network, run this. The network is `crawlstone-server_default` if you installed with
Docker Compose, and `crawlstone` if you went [container by container](docker.md).

```bash
docker network connect crawlstone-server_default <container of your proxy>
```

For a proxy on another machine, also publish the port at the server's private address instead of `127.0.0.1`. Never
publish it to the internet.

## Caddy

Caddy gets the certificate, sends the headers and lets WebSockets through by itself:

```text title="Caddyfile"
crawlstone.example.com {
	reverse_proxy 127.0.0.1:8080
}
```

## nginx

```nginx title="/etc/nginx/conf.d/crawlstone.conf"
map $http_upgrade $connection_upgrade {
    default upgrade;
    ''      close;
}

server {
    listen 443 ssl;
    server_name crawlstone.example.com;

    ssl_certificate     /etc/letsencrypt/live/crawlstone.example.com/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/crawlstone.example.com/privkey.pem;

    # A file sent to /v2/parse is larger than nginx's 1 MB, as is a batch of 10,000 addresses
    client_max_body_size 51m;

    location / {
        proxy_pass http://127.0.0.1:8080;
        proxy_http_version 1.1;

        proxy_set_header Host $host;
        proxy_set_header X-Forwarded-For $remote_addr;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection $connection_upgrade;

        # Above the 5 minutes a request may take
        proxy_read_timeout 330s;
    }
}
```

## Traefik

Traefik needs only labels at the container. This fits Traefik with the Docker provider, an entry point `websecure` and
a certificate resolver `letsencrypt`. For Docker Compose, put it into `compose.override.yml` beside `compose.yml`:

```yaml title="compose.override.yml"
services:
  crawlstone:
    labels:
      traefik.enable: "true"
      traefik.docker.network: crawlstone-server_default
      traefik.http.routers.crawlstone.rule: Host(`crawlstone.example.com`)
      traefik.http.routers.crawlstone.entrypoints: websecure
      traefik.http.routers.crawlstone.tls.certresolver: letsencrypt
      traefik.http.services.crawlstone.loadbalancer.server.port: "8080"
```

With plain Docker, give the same labels to the `docker run` of [step 5](docker.md#5-start-crawlstone):

```bash
  --label traefik.enable=true \
  --label traefik.docker.network=crawlstone \
  --label 'traefik.http.routers.crawlstone.rule=Host(`crawlstone.example.com`)' \
  --label traefik.http.routers.crawlstone.entrypoints=websecure \
  --label traefik.http.routers.crawlstone.tls.certresolver=letsencrypt \
  --label traefik.http.services.crawlstone.loadbalancer.server.port=8080 \
```

Connect Traefik's container to Crawlstone's network [as above](#tell-crawlstone-which-proxy-to-trust).

## Check it

```bash
curl -s -o /dev/null -w '%{http_code}\n' https://crawlstone.example.com/sign-in
```

It prints `200`, or `302` if there is no admin yet. Then sign in once, which also needs the WebSocket.

| You see | Do |
|---|---|
| `500` | Crawlstone doesn't trust the address your proxy connects from, or the proxy doesn't send `X-Forwarded-Proto` |
| `502` | The proxy can't reach Crawlstone. In a container, `127.0.0.1` is the container itself, so use `crawlstone:8080` |
| The page loads, but no button works | The proxy doesn't let WebSockets through |
| `504` on slow pages | Raise the proxy's timeout above 5 minutes |

To add a network to trust, use the first free number. With `compose.yml` that is `SERVER_TRUSTED_NETWORKS_1`, since it
sets number 0 itself.
