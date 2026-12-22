# S23 references

Public documentation pages, opened on 2026-12-22. They describe the products in words; no dashboard was looked at, since
each needs an account. What a page doesn't say is marked as our own choice.

## Settings

| Product and page | What the page says, borrowed | Our own choice |
|---|---|---|
| Vercel project settings (vercel.com/docs/project-configuration/project-settings) | Settings are split into named sections of one project | Section nav beside the content; each setting saves on its own, with its own error |
| Stripe API keys (docs.stripe.com/keys) | A live secret key is shown once and can't be revealed later; copy it first | The new signing secret in a dialog that only "I have stored it" closes |
| GitHub Actions secrets (docs.github.com/en/actions/how-tos/write-workflows/choose-what-workflows-do/use-secrets) | A list of secrets by name, each with an "Update" action for organization secrets | A stored secret reads only "Set", with "Replace" |

Search over all settings is our own choice.

## Audit log

| Product and page | What the page says, borrowed | Our own choice |
|---|---|---|
| GitHub audit log (docs.github.com/en/organizations/keeping-your-organization-secure/managing-security-settings-for-your-organization/reviewing-the-audit-log-for-your-organization) | Each entry names actor, action and time; filters by actor, action and date | "Actor did X" sentences; three selects whose values stay in the address |
| Vercel activity log (vercel.com/docs/activity-log) | Events in time order, with who did them; hovering the time gives the exact timestamp | Grouped by day; no icons per event |

Left out: query language and export (GitHub). Firecrawl's dashboard was not looked at.
