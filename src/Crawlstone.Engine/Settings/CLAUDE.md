# Traps: settings

- A section is saved, checked and put in force as a whole. One unreadable secret takes all its stored values out.
- `Revision` counts over all sections. A save returns its own; never compute the next one.
- Every publish reloads every options class, so an `OnChange` handler runs without a change of its own.
- Options built from other options, like OpenID Connect's from `IdentityProviderOptions`, read `IConfiguration` and
  need an `IOptionsChangeTokenSource`: the other monitor may still hold the old value while they reload.
- An invalid value that reached the configuration would throw at every read. `SettingsComposer` checks before.
- Two sections can share a configuration key, as those of the webhooks do. Compare sections, not their keys.
