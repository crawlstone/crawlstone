---
description: Try a scrape, a crawl or a search in the browser, see what Crawlstone returns, and take the request as cURL or C#.
---

# Playground

The Playground runs the same requests as the API, with a form in place of JSON. Use it to find the options a site needs,
then copy the finished request into your code.

## Scrape a page

Enter an address and select **Scrape**. The result says how the page was fetched and what the site answered, with a tab
for every format you chose:

| Format | What you get |
|---|---|
| Markdown | The readable text. You can switch between the finished page and its source |
| HTML, Raw HTML | The cleaned HTML, or the page as the site sent it |
| Links, Images | A table of each, with the text or the description |
| Screenshot | What the browser shows, or the full page |
| JSON | The data you describe in words or with a JSON Schema |
| Summary | A short text about the page |

JSON and Summary need a [language model](settings.md#language-model).

**Options** has everything else, in groups: the page, the request, the content, the cache and the actions. Its button says
how many differ from their default, and **Reset options** sets them back. These three change the most:

- **Main content only** leaves out menus, sidebars and footers. Turn it off when something you need is missing.
- **As a phone** loads the page the way a phone would.
- **Skip the cache** fetches the page now. Otherwise you may get a copy that is up to two days old.

## Actions

Actions work on the page before it is read: click, type, press a key, scroll, wait, run a script, or take a screenshot
or PDF on the way. Add them in the order they should happen, and move them with the arrows.

They run on the real site each time you select **Scrape**, so a form may really be sent. The
[API page](../api/scrape.md#actions) says what else to watch for.

## Crawl a site

The **Crawl** tab starts at an address and follows the links of the site. Set the most pages, how many links deep to go,
and which paths to take or leave out, as regular expressions. Formats and options are those of a scrape and hold for
every page.

**Start crawl** starts a [job](jobs.md) in your name and opens it. The crawl goes on when you close the page. Cancel it
on the job's page.

## Search the web

The **Search** tab finds web pages, news and images. Turn on **Scrape the pages found** to read the hits as well, and
narrow the search by time, country, language or site.

## Take the request with you

**Get code** shows the current form as cURL and C#, ready to copy, with `YOUR_API_KEY` where your key belongs.

The page's address holds the form too, so you can send someone the link. Opening it only fills in the form. Nothing runs
until they select **Scrape**, **Start crawl** or **Search**. Headers, typed text and scripts stay out of the address,
because they often hold passwords.

## Related

- [API](../api.md): the same requests from your code.
- [The request log](activity.md#the-request-log): every run of the Playground is in there as well.
