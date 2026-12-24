# Traps: settings

The page itself follows `src/Crawlstone/Components/CLAUDE.md`.

- A setting's version counts over all settings, so nobody can work out the next one: a change tells its own (`SavedVersion`).
- News counts as seen only after `ReadingTime`: a new way to act on a row goes with `_shownVersion` or `_baseVersion`, never with
  `State.Version`, and a test of it advances the clock first.
