# Traps: settings

- A setting's version counts over all settings. A change returns its own (`SavedVersion`); never compute the next one.
- News counts as seen only after `ReadingTime`. A new action on a row goes with `_shownVersion` or `_baseVersion`,
  never `State.Version`, and its test advances the clock first.
