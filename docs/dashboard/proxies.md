---
description: Add proxies for sites that refuse your server, import a list, and understand what their states mean.
---

# Proxies

Some sites refuse requests from a server's address. If you add proxies, Crawlstone fetches those pages again through one
of them. You need your own proxies from a provider, since Crawlstone comes with none.

By default a proxy is only used where a site refuses the direct way. [`PROXIES_USE`](../configuration.md#proxies)
changes that for all requests, and a single request can ask for a proxy or refuse one.

## Add proxies

**Add proxy** takes one proxy, of the type HTTP, HTTPS or SOCKS5. Enter its country if you know it, because requests for
that country prefer it.

**Import** takes a list with one proxy per line, up to 10,000 at a time:

```text
203.0.113.10:8080
203.0.113.11:8080:user:password
socks5://user:password@203.0.113.12:1080
```

**Preview** shows what will be added and which lines can't be read. Nothing is saved until you select **Import**.

Crawlstone tests each new proxy by itself. To test one again, choose **Test** from its menu.

## States

| State | Meaning |
|---|---|
| Available | It works |
| Not tested yet | Its first test hasn't finished, or couldn't tell |
| Failing | The last tries failed, but it is still used |
| Resting | It failed too often and gets a break: 10 minutes at first, then longer each time, up to two hours |
| Disabled | You switched it off |

Hover over **Failing** or **Resting** to see the last error. A proxy that refuses its password rests for an hour at
once. A proxy with an address in your own network is only used
once you allow it with [`PROXIES_ALLOWED_PRIVATE_HOSTS_0`](../configuration.md#proxies).

## Which type to buy

Choose SOCKS5. An HTTP or HTTPS proxy that passes every header on can leak its own password to sites without https,
and HTTPS only encrypts the way to the proxy.
