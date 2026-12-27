---
description: Connect a language model, rotate the webhook secret and set up the sign-in while Crawlstone runs.
---

# Settings

This page has the few settings you may want to change without a restart. All others are environment variables, listed
under [Configuration](../configuration.md).

What you save here applies at once and wins over the environment. For the language model and the sign-in, **Use the
configuration** deletes the stored values, secrets included, and goes back to the variables.

## Language model

The formats `json` and `summary` send the page to a language model. Any API that speaks OpenAI's format will do, hosted
or on your own machines.

| Field | What to enter |
|---|---|
| **Address** | Where the API answers, such as `https://api.openai.com/v1` |
| **API key** | The key, if your provider needs one |
| **Model** | The model's name as the provider writes it |

Save, then select **Test model**. It asks the model a small question and tells you how long the answer took, or what
went wrong.

## Webhooks

Crawlstone signs every webhook, so your receiver can check that it really comes from you. Unless you set
`WEBHOOKS_SIGNING_SECRET`, Crawlstone made the secret itself at the first start, and nobody has seen it yet.

Select **Rotate secret** to get a new one, and copy it into your receivers right away: it is shown once, and the old one
stops at once. The [API page](../api.md#webhooks) says how to check a signature.

## Sign-in

Here you connect the provider your team signs in with. [Connect a provider](sign-in.md#connect-a-provider) goes through
the fields.
