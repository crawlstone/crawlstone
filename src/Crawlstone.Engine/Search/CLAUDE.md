# Traps: search

- SearXNG answers 200 without a hit when its engines are refused (`unresponsive_engines`): treat that as a failure. It
  silently replaces an engine name it doesn't know with the defaults.
- `LoggedSearch` writes a search down before it is checked. Keep a new text field there only in a form a valid search
  takes.
- In Claude Code's cloud VM SearXNG finds nothing until it runs with `--network host` and has the VM's proxy in its
  `outgoing.proxies`.
