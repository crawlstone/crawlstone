# Flint

Flint turns web pages into LLM-ready content and searches the web. It is weboost's self-hosted, internal replacement
for Firecrawl, written in .NET.

This is the skeleton: the host, sign-in, the dashboard's shell and the tests. No feature is built yet.

## Run it

You need the .NET 11 SDK of `global.json` and Docker.

```bash
scripts/dev-services.sh           # Postgres and SearXNG, on 127.0.0.1
dotnet run --project src/Flint    # http://localhost:5080, signed in as a fake admin
dotnet test --solution Flint.slnx # needs Docker, brings its own Postgres
```

## Read on

- [docs/request.md](docs/request.md): the project brief, the source of truth for scope
- [docs/bootstrap.md](docs/bootstrap.md): what exists, commands, ports, settings, decisions
- [docs/ui-rules.md](docs/ui-rules.md): the rules for everything a person sees
- [CLAUDE.md](CLAUDE.md): how code, tests and commits are written here
