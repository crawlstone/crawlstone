# Traps: the build

- `.github/workflows/` is generated. Change `Build.CI.GitHubActions.cs`, run `./build.sh --help` and commit both.
- Give every target that publishes its own `Requires(() => Host is GitHubActions)`. Fallout checks `OnlyWhenStatic`
  first, and a target skipped by it takes its requirements along.
- A generated workflow has one job. What needs other permissions is a workflow of its own, as the docs are.
- After a changed package run `dotnet restore build` and commit `packages.lock.json`, or the restore on GitHub fails.
