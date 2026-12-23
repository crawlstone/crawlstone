# Traps: proxies, in `Fetching/Http` and `Fetching/Robots` too

- A proxy at a private address, this machine included, is unused until `Crawlstone:Proxies:AllowedPrivateHosts` names
  it.
- Over plain http a site's answer through an `http` proxy looks like the proxy's own, and whoever has pages fetched may
  own the site. `CarriedAnswers` asks the proxy for a tunnel to tell them apart; blame a proxy for nothing a site can
  bring about, report it as `ProxyFault.Suspect` and let its test decide.
- The failed test of a suspicion counts like one failed page, every other failed test rests the proxy at once
  (`ProxyHealthChange.IsCertain`). Whoever takes a proxy from `ProxyCheckQueue` releases it, or it is never tested
  again.
- A proxy that breaks connections off counts as failed only if nothing came through it for two minutes and no test can
  tell (`ProxyTestability`): some do so for every site that is down. That a test page was away is forgotten after ten
  minutes.
- `SocketsHttpHandler` answers every 407 to a plain-http page with the password of an `http` proxy, also one the site
  sent. So no handler has it: `HttpExchange` adds it once the proxy asked itself, and uses each connection once, since
  some proxies read a connection's first request only. Open: one that asks and passes every header on.
- Such a 407 is the site's only once a tunnel to it opened with the same login (`ProxyLogins`). A proxy that hangs,
  hangs up or answers 429 or 5xx when Crawlstone asks it said nothing: never read that as a no.
- What an `http` proxy carried as robots.txt is stored for everybody only when it is a 2xx, 404 or 410 (`RobotsPolicy`):
  any other refusal may be the proxy's own, so it holds for that proxy alone, for a minute.
- Whatever writes or deletes a proxy's health takes its lock (`ProxyHealthStorage`) after the lock of the proxies, never
  before it, and a write under way is not cancelled: cut off as it commits, it would be counted twice.
- What only the queue of proxy tests in memory knows ends with the instance. A test a proxy must get is owed with the
  change itself (`ProxyHealthStorage.OweTestsAsync`), and whichever instance looks later runs it.
- `ChangeAsync` takes the proxy its caller has seen, and answers with the present one when it is another by now. The
  sheet counts a change as seen only once the focus on its notice has answered, and lets untouched fields follow at the
  press.
- Nothing pasted or typed into the sheets reaches a log, a toast or an exception: a failure is told by its type.
