---
description: Try a scrape or a search in the browser, see what Crawlstone returns, and copy the request as cURL or C#.
---

# Playground

The Playground runs the same requests as the API, with a form in place of JSON. Use it to find the options a site needs,
then copy the finished request into your code.

## Scrape a page

Enter an address and select **Scrape**. The result says how the page was fetched and what the site answered, with a tab
for every format you ticked:

| Format | What you get |
|---|---|
| Markdown | The readable text. You can switch between the finished page and its source |
| HTML, Raw HTML | The cleaned HTML, or the page as the site sent it |
| Links, Images | A table of each, with the text or the description |
| Screenshot | What the browser shows, or the full page |
| JSON | The data you describe in words or with a JSON Schema |
| Summary | A short text about the page |

JSON and Summary need a [language model](settings.md#language-model).

These three options change the most:

- **Main content only** leaves out menus, sidebars and footers. Turn it off when something you need is missing.
- **As a phone** loads the page the way a phone would.
- **Skip the cache** fetches the page now. Otherwise you may get a copy that is up to two days old.

**More options** has the rest, for example waiting for an element, a proxy, your own headers, or CSS selectors for the
parts to keep or leave out.

## Actions

Actions work on the page before it is read: click, type, press a key, scroll, wait, run a script, or take a screenshot
or PDF on the way. Add them in the order they should happen, and move them with the arrows.

They run on the real site each time you select **Scrape**, so a form may really be sent. The
[API page](../api.md#actions) says what else to watch for.

## Search the web

The **Search** tab finds web pages, news and images. Tick **Scrape the pages found** to read the hits as well, and
narrow the search by time, country, language or site.

## Take the request with you

**Copy request** gives you the current form as cURL or C#, with `YOUR_API_KEY` where your key belongs.

The page's address holds the form too, so you can send someone the link. Opening it only fills in the form. Nothing runs
until they select **Scrape** or **Search**. Headers, typed text and scripts stay out of the address, because they often
hold passwords.

## Related

- [API](../api.md): the same requests from your code.
- [The request log](activity.md#the-request-log): every run of the Playground is in there as well.
