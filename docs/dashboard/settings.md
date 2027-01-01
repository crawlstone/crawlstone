---
description: What you can change while Crawlstone runs, from fetching and proxies to the language model and the sign-in.
---

# Settings

Most of what you would tune while Crawlstone runs is on this page. A few things stay in the
[configuration](../configuration.md) alone, see [what is not here](#what-is-not-here).

What you save applies at once and wins over the environment. A text or secret says whether it is **Configured** or **Not
configured**, wherever its value comes from. **Reset** deletes the stored values of a section, secrets
included, and goes back to the variables.

A key or client secret stays with the address it was entered for. If you change the address of the language model or the
issuer of the sign-in, enter the secret again, also when a variable sets it. If the new model needs no key, enter any
text.

Each section has its own address, so you can link to it. If you open another section before you save, what you typed
stays, and the list marks the section as **Not saved**. It is gone once you leave the settings.

| Section | What you set there |
|---|---|
| **Fetch** | robots.txt, the user agent, how hard Crawlstone works at one host, timeouts and sizes |
| **Browser** | Whether and how pages are loaded in Chrome, and how many at once. Raise the [memory](../operations.md#memory) first |
| **Proxies** | When a proxy is used and when it rests. You add the proxies themselves [on their own page](proxies.md) |
| **Cache** | Whether a stored page may answer a request, and how old it may be |
| **Content** | How much of a page or document is read |
| **Language model** | See [below](#language-model) |
| **Search** | SearXNG's address and the keys of Brave, Serper and Litescrape |
| **Jobs** | How many pages crawls and batches fetch at once, and how long results stay |
| **Limits** | How much API keys may ask for |
| **Webhooks** | See [below](#webhooks) |
| **Sign-in** | See [below](#sign-in) |
| **Retention** | How long the request log, files and the audit log are kept |

The [configuration page](../configuration.md) has the default and the range of every setting.

## Language model

The formats `json`, `summary`, `question` and `highlights` send the page to a language model. Any API that speaks
OpenAI's format will do, hosted or on your own machines.

| Field | What to enter |
|---|---|
| **Address** | Where the API answers, such as `https://api.openai.com/v1` |
| **API key** | The key, if your provider needs one |
| **Model** | The model's name as the provider writes it |

The other fields have defaults that suit most models. Save, then select **Test model**. It asks the model a small
question and tells you how long the answer took, or what went wrong.

## Webhooks

Crawlstone signs every webhook, so your receiver can check that it really comes from you. Unless you set
`WEBHOOKS_SIGNING_SECRET`, Crawlstone made the secret itself at the first start, and nobody has seen it yet.

Select **Rotate secret** to get a new one, and copy it into your receivers right away: it is shown once, and the old one
stops at once. The [Webhooks page](../api/webhooks.md#check-the-signature) says how to check a signature. With
`WEBHOOKS_SECRET_PER_KEY`, the receivers of a key's jobs need the new secret of that key instead.

## Sign-in

Here you connect the provider your team signs in with. [Connect a provider](sign-in.md#connect-a-provider) goes through
the fields.

## What is not here

- **What guards your network:** the private hosts and proxies that may be reached, and the addresses that are refused.
- **The order of the search providers.**
- **What Crawlstone needs to start:** the database, the encryption key, Chrome and its sandbox, and trusted proxies.
