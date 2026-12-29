# Traps: proxies, `Fetch/Http`, `Fetch/Robots`

- A proxy at a private address, this machine included, is unused until `Proxies:AllowedPrivateHosts` names
  it.
- Nothing pasted or typed into the sheets reaches a log, toast or exception. Tell a failure by its type.

## Whose fault is it

- Over plain http a site's answer looks like the proxy's own, and the site may be hostile. Never blame a proxy for what
  a site can cause: report `ProxyFault.Suspect` and let its test decide. `CarriedAnswers` tells the two apart.
- A suspicion's failed test counts like one failed page. Any other failed test rests the proxy at once
  (`ProxyHealthChange.IsCertain`).
- A proxy that breaks off counts as failed only if nothing came through it for two minutes and no test can tell
  (`ProxyTestability`).
- A robots.txt fetched through an `http` proxy is stored for everybody only when it is a 2xx, 404 or 410. Any other
  refusal holds for that proxy alone.

## Passwords

- `SocketsHttpHandler` answers every 407 on a plain-http page with the proxy's password, even one the site sent. So no
  handler gets it: `HttpExchange` adds it once the proxy itself asked, on a new connection each time.
- A 407 is the site's only once a tunnel opened with the same login (`ProxyLogins`). A proxy that hangs or answers 429
  or 5xx said nothing.

## Traffic

- Whatever a request sends through a proxy needs its `ProxyTraffic`. Without one it compiles and counts for nobody.
- Requests share connections, so `SiteTraffic` counts per site and the next to end takes it all.

## State

- Lock a proxy's health (`ProxyHealthStorage`) after the lock of the proxies, never before. Don't cancel a write under
  way, or it is counted twice.
- Whoever takes a proxy from `ProxyCheckQueue` releases it, or it is never tested again. A test a proxy must get is
  saved with the change (`OweTestsAsync`), since the queue ends with the process.
- `ChangeAsync` takes the proxy its caller has seen, and returns the present one if it changed meanwhile.
