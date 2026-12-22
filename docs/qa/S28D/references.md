# S28D references, a secret that is shown once

Read on 2026-12-22: Stripe's [API keys](https://docs.stripe.com/keys), GitHub's
[personal access tokens](https://docs.github.com/en/authentication/keeping-your-account-and-data-secure/managing-your-personal-access-tokens)
and shadcn/ui's [Alert](https://ui.shadcn.com/docs/components/alert). The dashboards need an account, so this follows
what their pages describe. Firecrawl's dashboard was not looked at. The dialog itself follows `../S22/references.md`.

| Pattern | Product | Borrowed | Left out |
|---|---|---|---|
| Ending the reveal | Stripe | The secret comes before the step that ends it, and the text says it can't be seen later | The field for where it was stored |
| Copy | GitHub, Stripe | A copy action beside the value; the value itself can be selected as well | Copying by a click on the value: a failed copy would go unnoticed |
| The note that holds somebody | shadcn/ui Alert | A leading icon, short text beside it, the warning color on the icon alone | The box: a border would make the dialog grow as the note comes |

## The note, in place

- The hint, the outcome of a copy, the held note and "somebody replaced it" share one line below the secret. The held
  note takes the hint's place, in the foreground color, medium weight, with the warning icon, as `role="alert"`.
- The line keeps the room of its longest sentence: one row, on a phone two. Measured in Chrome, the dialog keeps its
  place and size through all four states: 256 px high at 1440 and 1024 px, 312 px at 390 px.
- Focus stays on "Copy", which is what the note asks for.

## Screenshots

`<which>-<state>-<width>-<theme>.png`, with example values. `key` is the API keys page, `signing-secret` the webhook
settings, `replaced` the example in `/dev/ui`. States: `new`, `held` after Escape, `copy-failed-held` after a copy the
browser refused and Escape. axe-core 4.10.2 found nothing in the dialog in any of them.
