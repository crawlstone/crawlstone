---
description: Read one page as markdown, HTML, links, a screenshot, a summary or JSON, and act on it first if you need to.
---

# Scrape

`POST /api/v1/scrape` reads one page, PDF, Word, Excel or PowerPoint file. Only `url` is required:

```bash
curl https://crawlstone.example.com/api/v1/scrape \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{
    "url": "https://example.com",
    "formats": ["markdown", "links", {"type": "screenshot", "fullPage": true}]
  }'
```

## Formats

`formats` lists what you want back. A format is a name, or an object with the name as `type` and its options. Each comes
back under its own name.

| Format | Returns | Options |
|---|---|---|
| `markdown` (default) | the main content as markdown | `includeLinks`, `includeImages`, both `true` |
| `html` | the main content as clean HTML | |
| `rawHtml` | the page's HTML as it came | |
| `rawBase64` | the page's bytes in base64, also of a file Crawlstone can't read, up to 50 MB | alone, the page is fetched without a browser |
| `links` | every link with its text | `includeText`: `false` without texts, `true` with an empty one where a link has none |
| `images` | every image with its alt text | `includeAlt`, the same for alt texts |
| `emails` | the email addresses in the main content | |
| `phoneNumbers` | its phone numbers that start with a country code, as `+43512123456` | |
| `attributes` | attributes of any element of the page | `selectors`, a list of `{"selector": "li", "attribute": "data-id"}` |
| `screenshot` | a link to a picture, which works for 24 hours without a key | `fullPage`, or `selector` for one element, or `clip` with `x`, `y`, `width`, `height`; `format` (`png`, `jpeg` or `webp`), `quality`, `viewport` up to 7680 x 4320 |
| `summary` | a short summary | needs a [language model](../dashboard/settings.md#language-model) |
| `json` | data in the shape you ask for | `schema`, `prompt` or both; needs a language model |
| `question` | in `answer`, the answer to a question about the page | `question`; needs a language model |
| `highlights` | the passages that fit a query, empty when none does | `query`, `maxCharacters` (100 to 20000); needs a language model |

To get data in a shape of your own, send a JSON Schema:

```json
{
  "url": "https://example.com/products/42",
  "formats": [
    {
      "type": "json",
      "prompt": "The product on this page",
      "schema": {
        "type": "object",
        "properties": {
          "name": { "type": "string" },
          "price": { "type": "number" }
        },
        "required": ["name"]
      }
    }
  ]
}
```

## Options

They lie in groups, and all of them have defaults. [Search](search.md), [crawls and batches](crawl.md) take the same
ones under `scrape`.

| Field | Default | What it does |
|---|---|---|
| `content.mainOnly` | `true` | Leaves out menus, headers, footers and sidebars |
| `content.include` | | CSS selectors of the parts to keep, each on lines of its own. Turns `mainOnly` off |
| `content.exclude` | | CSS selectors of the parts to leave out |
| `content.removeBase64Images` | `true` | Replaces images inside the page's text by their alt text |
| `content.base64ImagesInHtml` | `false` | Keeps those images in `html`, and replaces them in the markdown alone |
| `browser.mode` | `auto` | `auto` uses Chrome when the page needs it, `always` every time, `never` not at all |
| `browser.waitForSelector` | | Waits for an element |
| `browser.waitForMs` | `0` | Waits longer after the page is ready |
| `browser.mobile` | `false` | Loads the page as on a phone |
| `browser.blockAds` | `true` | Skips known hosts of ads, tracking and consent banners |
| `browser.viewport` | | Size of Chrome's window, such as `{ "width": 800, "height": 600 }` |
| `browser.colorScheme` | `light` | `dark` asks for the page's dark colors |
| `browser.includeFrames` | `true` | Reads frames of the page's own site as part of it |
| `browser.actions` | | [Steps](#actions) to run before the page is read |
| `request.timeoutMs` | `60000` | Time for the whole request, 1,000 to 300,000 |
| `request.headers` | | Extra headers for the site |
| `request.languages` | | Languages to ask the page for, such as `["de-AT", "de"]` |
| `request.proxy` | `auto` | `auto`, `always` or `never` use one of your [proxies](../dashboard/proxies.md) |
| `request.country` | | The country that proxy should be in, such as `at`. Without one there another serves, and `warnings` says so. Chrome tells the page its timezone |
| `request.skipTlsVerification` | `false` | Accepts a broken certificate |
| `cache.maxAgeMs` | two days | The oldest stored page you accept. `0` always fetches |
| `cache.minAgeMs` | | Answers from the cache alone, with a page at least this old |
| `cache.store` | `true` | Whether later requests may get this page from the cache |
| `documents.parse` | `true` | Reads PDFs, Word, Excel and PowerPoint files |
| `documents.returnUnread` | `false` | Without `parse`, gives a file back in `rawBase64` instead of failing with 422 |
| `documents.maxPages` | `500` | Reads only so many of their pages |
| `documents.pages` | `false` | Gives each page of a PDF by itself too, as `pages` with `pageNumber` and `markdown` |
| `documents.pageMarkers` | `false` | Writes a rule and `<!-- page 2 -->` where the next page of a PDF begins |

## Actions

Actions click, type, scroll or wait before the page is read, in Chrome and in your order:

```json
{
  "url": "https://example.com/login",
  "browser": {
    "actions": [
      { "type": "type", "selector": "#user", "text": "ada" },
      { "type": "type", "selector": "#password", "text": "…" },
      { "type": "click", "selector": "button[type=submit]" },
      { "type": "wait", "selector": ".account" }
    ]
  }
}
```

| `type` | Fields |
|---|---|
| `click` | `selector`, and `all` for every match instead of the first, or for none if nothing matches |
| `type` | `text`, and `selector` to focus an element first |
| `press` | `key`, such as `Enter` or `Control+A`. Shortcuts that copy or paste are refused |
| `scroll` | `direction` (`up`, `down`, `left`, `right`), `amount` (pixels, `viewport` or `max`), `selector`, and `maxScrolls` for a list that grows: up to 50 times, until nothing new comes |
| `wait` | either `milliseconds` or `selector`, which waits until the element shows |
| `script` | `source`, JavaScript whose value comes back under `actions.scripts` |
| `screenshot` | `fullPage`, `selector` or `clip`, `format`, `quality`, `viewport`. Under `actions.screenshots` |
| `scrape` | keeps the HTML as it is at this step, under `actions.scrapes` |
| `pdf` | `format` such as `A4`, `landscape`, `scale`. Under `actions.pdfs` |

`actions.outcomes` lists each action with its `status` (`applied`, `failed` or `skipped`) and `durationMs`.

What to know before you use them:

- **They run once.** Crawlstone never retries a page after its first action. Chrome itself may resend a request when a
  connection breaks, so don't trigger what must never happen twice.
- **They stay on the site you name.** If the page leaves for another site by itself, the rest is skipped with a warning.
  For a login, request the address of the login page.
- **They follow your own click.** If your click leads to another site, the next action types there, passwords included.
- **Frames of other sites**, such as payment forms, can't be typed into. Request the frame's address.
- **Keep secrets out of selectors.** They show up in errors and in the request log.

## The answer

Besides the formats you asked for, every answer has these:

| Field | What it says |
|---|---|
| `finalUrl`, `statusCode` | Where the page was after redirects, and what the site answered |
| `metadata` | Title, description, language, author, dates, headings, other versions, Open Graph and JSON-LD |
| `fetch.rung` | How the page was fetched: `http`, `browser`, `proxyHttp` or `proxyBrowser` |
| `fetch.cache` | `hit` for a stored page, `miss` for a fresh one, `bypass` when the cache wasn't asked |
| `fetch.attempts` | Every try with its outcome |
| `timedOutFormats` | `json` or `summary`, when the language model took too long for it |
| `warnings` | What may be wrong with the page, such as a cut or an unfinished one |

## What may surprise you

- **A page can be two days old.** Send `"cache": {"maxAgeMs": 0}` for a fresh one. All keys share the cache.
- **A site's own 404 is a success** with `statusCode` 404.
- **A slow page may come back unfinished**, with a warning, after half of its time. Raise `request.timeoutMs`.
- **Main content leaves out** comments, newsletter boxes, consent texts and cards that are mostly links. Send
  `"content": {"mainOnly": false}` for everything.
- **A consent page can come back as the page**, with a warning. Crawlstone clicks nothing by itself.
