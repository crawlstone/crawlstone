# Public sites through Crawlstone, second look, 2026-12-22

From slice S29B: `main` at `3b5cf81`, Chrome 159, native scrape with defaults (`markdown`, `links`, `html`), no cache read, six at once, from a cloud VM behind a proxy.
`Text` is characters of Markdown, `Chrome` those a plain Chrome shows (menus and consent dialogs included). None of these sites was in S29A. The findings are in `ledger/reports/S29B-1.md` and `S29B.md`.

| Address | Status | Rung | Seconds | Text | Chrome | Attempts, or the error |
|---|---|---|---|---|---|---|
| https://www.tagesschau.de/ | 200 | http | 4.5 | 33864 | 18592 | http ok 200 |
| https://kurier.at/ | 200 | http | 4.3 | 101946 | 18208 | http ok 200 |
| https://www.diepresse.com/ | 200 | http | 3.8 | 31403 | 24268 | http ok 200 |
| https://www.nzz.ch/ | 200 | http | 3.8 | 29773 | 23693 | http ok 200 |
| https://elpais.com/ | 403 | browser | 9.6 | 0 | status 403 | http blocked 403 (Refused by DataDome), browser blocked 403 (Refused by DataDome) |
| https://nos.nl/ | 200 | http | 3.8 | 11805 | 8282 | http ok 200 |
| https://apnews.com/ | 403 | browser | 3.9 | 248 | status 403 | http blocked 403 (Challenge by Cloudflare), browser blocked 403 (Challenge by Cloudflare) |
| https://www.npr.org/ | 200 | http | 1.2 | 158780 | 11022 | http ok 200 |
| https://kubernetes.io/docs/concepts/overview/ | 200 | http | 1.0 | 10895 | 10771 | http ok 200 |
| https://docs.docker.com/compose/ | 200 | http | 0.8 | 2337 | 2831 | http ok 200 |
| https://vuejs.org/guide/introduction.html | 200 | http | 0.7 | 10936 | 10420 | http ok 200 |
| https://svelte.dev/docs/svelte/overview | 200 | http | 0.5 | 1467 | status 403 | http ok 200 |
| https://doc.rust-lang.org/book/ch04-01-what-is-ownership.html | 200 | http | 0.5 | 29035 | 29291 | http ok 200 |
| https://htmx.org/docs/ | 200 | http | 1.1 | 90200 | 73476 | http ok 200 |
| https://sqlite.org/lang_select.html | 200 | http | 0.9 | 42388 | 35883 | http ok 200 |
| https://mathworld.wolfram.com/BayesTheorem.html | 200 | http | 0.6 | 8465 | 4046 | http ok 200 |
| https://www.ris.bka.gv.at/ |  |  | 0.9 |  |  | 403 `robots_denied`: robots.txt answered 503, so the page may not be fetched |
| https://www.destatis.de/DE/Home/_inhalt.html |  |  | 0.9 |  |  | 403 `robots_denied`: robots.txt answered 503, so the page may not be fetched |
| https://european-union.europa.eu/index_en | 200 | http | 0.6 | 4063 | 3327 | http ok 200 |
| https://www.mediamarkt.at/ | 200 | browser | 4.7 | 14558 | status 403 | http blocked 403 (Challenge by Cloudflare), browser ok 200 |
| https://www.thomann.de/at/index.html | 200 | http | 2.8 | 32967 | 5102 | http ok 200 |
| https://www.decathlon.at/ | 403 | browser | 3.2 | 266 | status 403 | http blocked 403 (Challenge by Cloudflare), browser blocked 403 (Challenge by Cloudflare) |
| https://material.angular.dev/components/button/overview | 200 | browser | 3.4 | 6700 | 7343 | http empty 200 (The page shows no text and no image), browser ok 200 |
| https://primeng.org/button | 200 | http | 2.2 | 3696 | 25299 | http ok 200 |
| https://meta.discourse.org/ | 200 | browser | 7.5 | 1013 | 2738 | http empty 200 (The page is filled by its script), browser ok 200 |
| https://mastodon.social/explore | 200 | browser | 7.7 | 11547 | 11493 | http empty 200 (The page is filled by its script), browser ok 200 |
| https://www.chefkoch.de/rezepte/745721177147257/Lasagne.html | 200 | http | 0.6 | 10845 | status 403 | http ok 200 |
| https://www.timeanddate.com/worldclock/austria/vienna | 403 | browser | 4.2 | 68 | status 403 | http blocked 403 (Challenge by Cloudflare), browser blocked 403 (Challenge by Cloudflare) |
| https://www.worldometers.info/world-population/ | 200 | http | 1.6 | 63830 | 26925 | http ok 200 |
| https://www.ynet.co.il/home/0,7340,L-8,00.html | 200 | http | 1.8 | 59646 | timeout | http ok 200 |
| https://ar.wikipedia.org/wiki/فيينا | 200 | http | 1.4 | 89739 | status 429 | http ok 200 |
| https://www.manner.com/ | 200 | http | 1.9 | 5901 | 1937 | http ok 200 |
| https://www.zotter.at/ | 200 | browser | 6.5 | 9032 | status 403 | http blocked 403 (Refused by Cloudflare), browser ok 200 |
| https://www.doppelmayr.com/ | 200 | browser | 3.9 | 36 | 2469 | http empty 200 (The page is filled by its script), browser ok 200 |
| https://www.rosenbauer.com/de/at/ | 404 | http | 1.2 | 656 | status 404 | http ok 404 |
| https://www.voestalpine.com/group/de/ | 200 | http | 1.9 | 4653 | 3883 | http ok 200 |
| https://www.blum.com/at/de/ | 200 | http | 1.2 | 38992 | 5031 | http ok 200 |
| https://www.palfinger.com/de | 200 | http | 1.8 | 10532 | 4595 | http ok 200 |
| https://www.fronius.com/de-at/austria | 200 | http | 1.8 | 3841 | 5604 | http ok 200 |
| https://www.swarovski.com/de-AT/ |  |  | 5.2 |  |  | 403 `robots_denied`: robots.txt did not answer within 5 seconds, so the page may not be fetched |
| https://www.loacker.com/at/de | 404 | http | 1.0 | 1 | status 404 | http ok 404 |
| https://www.sonnentor.com/de-at | 200 | http | 1.6 | 18880 | 4766 | http ok 200 |
| https://www.kapsch.net/de | 200 | http | 1.2 | 13131 | 11760 | http ok 200 |
| https://www.runtastic.com/ | 200 | http | 0.7 | 112 | 109 | http ok 200 |
| https://www.trotec-laser.com/de |  |  | 5.2 |  |  | 403 `robots_denied`: robots.txt did not answer within 5 seconds, so the page may not be fetched |
| https://www.wienerberger.at/ | 200 | http | 1.5 | 13249 | 4266 | http ok 200 |
| https://www.josko.com/de-at | 404 | http | 1.3 | 1607 | status 404 | http ok 404 |
| https://www.gmundner.at/ | 200 | http | 2.8 | 24431 | 5135 | http ok 200 |
| https://www.strabag.com/ | 200 | http | 1.0 | 17215 | 7213 | http ok 200 |
| https://www.andritz.com/group-en | 200 | http | 1.0 | 24142 | 11337 | http ok 200 |
| https://www.lenzing.com/ | 200 | http | 2.9 | 2867 | 5505 | http ok 200 |
| https://www.wolford.com/de-at/ | 200 | http | 0.8 | 3027 | 2745 | http ok 200 |
| https://www.egger.com/de/ | 200 | http | 1.7 | 15780 | 8519 | http ok 200 |
| https://www.getzner.com/de | 200 | http | 1.0 | 25996 | 34054 | http ok 200 |
| https://www.rauch.cc/ | 200 | http | 1.4 | 3859 | 2920 | http ok 200 |
| https://www.stiegl.at/de | 200 | browser | 7.4 | 28967 | status 403 | http blocked 403 (Challenge by Cloudflare), browser ok 200 |
| https://www.ottakringerbrauerei.at/de/ | 200 | http | 1.4 | 3763 | 4247 | http ok 200 |
| https://www.vetropack.com/de/ | 200 | http | 1.5 | 12601 | 4036 | http ok 200 |
| https://www.alpla.com/de | 200 | http | 1.2 | 3556 | 2827 | http ok 200 |
| https://www.ktm.com/de-at.html | 200 | http | 1.1 | 8681 | 4150 | http ok 200 |
| https://www.haberkorn.com/at/de/ | 200 | http | 1.9 | 24707 | 9456 | http ok 200 |
| https://www.greiner.com/de/ | 404 | browser | 3.7 | 5446 | status 403 | http blocked 403 (Challenge by Cloudflare), browser ok 404 |
| https://www.binderholz.com/ | 200 | http | 1.4 | 9281 | 6569 | http ok 200 |
| https://www.umdasch.com/de/ | 200 | http | 1.3 | 29608 | 3652 | http ok 200 |
| https://www.doka.com/at/index | 200 | http | 0.4 | 15036 | 7187 | http ok 200 |
| https://www.engelglobal.com/de/at | 200 | http | 1.6 | 13366 | 7329 | http ok 200 |
| https://www.kremsmueller.com/ | 200 | http | 1.6 | 21528 | 2831 | http ok 200 |
| https://www.adlerlacke.com/at |  |  | 5.1 |  | status 502 | 403 `robots_denied`: robots.txt did not answer within 5 seconds, so the page may not be fetched |
