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
that country prefer it. Without one there, another proxy serves and the result has a warning.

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
once you allow it with [`PROXIES_ALLOWED_PRIVATE_HOSTS_0`](../configuration.md#proxies). Close such a proxy to that
network.

## Which type to buy

Start with a few **static ISP proxies**, also sold as static residential. Try them on the sites that refuse you before
you buy more: a proxy only changes the address, and some sites look at more than that.

| Type | Buy it when |
|---|---|
| Static ISP | You start. Each address is a proxy of its own, and most plans charge per address |
| Rotating residential | A site refuses ISP addresses too. Most plans charge per gigabyte |
| Datacenter | Price matters most. Sites refuse these addresses most often |

Choose SOCKS5. An HTTP or HTTPS proxy that passes every header on can leak its own password to sites without https,
and HTTPS only encrypts the way to the proxy.

Don't mix types at first. Crawlstone doesn't know which proxy costs more, so it can't save the expensive ones.

## Rotating proxies

A rotating plan has one address for all its proxies, and Crawlstone counts that as a single proxy. Once a site refuses
it, that site gets no proxy for 30 minutes. So import one line per session instead, 20 for a start:

```text
socks5://user-country-at-session-a1:password@gate.example.com:7000
socks5://user-country-at-session-a2:password@gate.example.com:7000
```

- How the user name is written differs by provider. Look for "sticky sessions" in its docs, and let a session last 30
  minutes.
- The session has to be in the user name. Lines that differ only in the password count as the same proxy.
- Name the country in the user name and in the import. Crawlstone only uses its own field to choose a proxy, and
  doesn't tell the provider.

## When the list changes

An import only adds proxies. If your provider replaces addresses, import the new list and remove the old proxies. A new
password has to be entered at each proxy.
