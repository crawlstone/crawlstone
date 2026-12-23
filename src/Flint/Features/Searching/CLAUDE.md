# Traps: search

- In Claude Code's cloud VM a container reaches the internet only through the VM's proxy. `scripts/dev-services.sh`
  arranges that for SearXNG; a plain `docker compose up searxng` starts there but finds nothing.
- SearXNG answers 200 without a hit when its engines are refused (`unresponsive_engines`): that is a failure, and an
  engine name it doesn't know is silently replaced by the defaults.
- `LoggedSearch` writes a search down before anybody has checked it: a new text field is kept there only in the form a search takes.
