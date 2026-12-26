# Traps: settings and start

## Settings and start

- Read and check a bootstrap setting by hand: the binder takes `30` for 30 days, for example. A wrong value fails with
  the setting's name and what to write, and gets a row in `WrongSettingTests`.
- Secrets of the settings are read in `StartingAsync`. What must come before that, as `KeyRingRotation` does, is a
  lifecycle service registered ahead of the features.
