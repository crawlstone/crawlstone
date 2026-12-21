# Changelog

## 2.1.0 2026-04-02

### Added

- `Client.lamps(room=...)` filters by room ([#41](https://www.example.test/issues/41)).
- Timeouts per call.

### Fixed

- A token with `` ` `` no longer breaks the header.
- Files named `*_old.*` are skipped.

***

## 2.0.0

~~Python 3.8~~ is no longer supported. Use a\_b\_c names, not \*stars\*.

```
- old: client.get()
+ new: client.lamps()
```
