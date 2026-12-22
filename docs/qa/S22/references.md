# S22 references, the API keys page

Read on 2026-12-22: Stripe's [API keys](https://docs.stripe.com/keys) and OpenAI's
[help article on finding a key](https://help.openai.com/en/articles/4936850-where-do-i-find-my-openai-api-key).
The dashboards themselves need an account, so list and dialog layout follow what those pages describe, and shadcn/ui
for dialogs, menus and tables. Firecrawl's dashboard was not looked at.

| Pattern | Product | Borrowed | Left out |
|---|---|---|---|
| Key list | Stripe | A row per key with name, the key's ending, created, last used; actions in an overflow menu per row | Permissions, access policies, notes |
| New key | Stripe, OpenAI | The key is shown once, with copy and a plain warning that it can't be seen again | OpenAI's choice of project and scope |
| Closing the reveal | Stripe | A deliberate step ends it ("I have stored it"); Escape and the close button don't throw the key away | Stripe's note of where the key was stored |
| Rotate | Stripe | A choice of how long the old key keeps working, "now" among them, and the row says when it stops | Scheduling a rotation |
| Revoke | Stripe ("Expire key") | A confirm dialog that names the effect, with the last use beside it | Typing the name to confirm, which the plan rules out |
| Usage snippet | Stripe | cURL and the SDK below the list, with an environment variable instead of a real key | Language tabs beyond these two |
