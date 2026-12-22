# 30 Content

From a fetched page to markdown, clean HTML, links, images, metadata, documents and LLM answers. Library facts and
sample output: `research/engine.md` §3, §4.

## 1. Contracts (`Features/Content`)

```csharp
public interface IContentReader { Task<PageContent> ReadAsync(FetchedPage page, ContentOptions options, ContentNeeds needs, CancellationToken cancellationToken); }

public sealed record ContentOptions(bool MainOnly, IReadOnlyList<string> Include, IReadOnlyList<string> Exclude, bool RemoveBase64Images);
public sealed record PageContent(string? Markdown, string? Html, string? RawHtml, IReadOnlyList<PageLink> Links,
    IReadOnlyList<PageImage> Images, PageMetadata Metadata, IReadOnlyList<Uri> DiscoveredLinks, IReadOnlyList<string> Warnings);

internal interface IDocumentParser { bool CanParse(DocumentKind kind); Task<ParsedDocument> ParseAsync(Stream content, DocumentOptions options, CancellationToken cancellationToken); }
```

`ContentNeeds` says which parts are wanted; nothing else is computed, except `DiscoveredLinks` and metadata, which are
always there. Everything runs on parsed DOMs with AngleSharp; regular expressions never touch HTML.

## 2. Pipeline

1. **Kind.** `ContentSniffer`: magic bytes first (`%PDF-`, ZIP with `word/document.xml`), then content type, then a
   look at the text. Kinds: Html, Pdf, Docx, Json, Xml, Text, Markdown, Unsupported.
2. **Decode** text: BOM, then the header's charset, then `<meta>` within 1,024 bytes, then UTF-8 when valid, then
   windows-1252. Code pages provider registered once. An unknown charset name counts as missing.
3. **Parse** with AngleSharp, no scripting, no loading.
4. **Base:** `<base href>` else the final URL. Every `href`, `src`, `srcset`, `poster` becomes absolute once, here.
   `javascript:` links lose their target.
5. **Metadata, discovered links** from the full DOM.
6. **Raw HTML** is the body as decoded (HTTP) or serialized (browser), untouched.
7. **Clean** (§3), **main content** (§4) → `Html`.
8. **Links, images** from the cleaned HTML, so they match what the caller sees. (Crawl uses `DiscoveredLinks`.)
9. **Markdown** from the cleaned HTML (§5).

The whole step has 30 s and runs on a limited scheduler (`cores` parallel), so a large page cannot starve requests.
Input HTML over 20 MB is `too_large`; DOM depth over 512 is flattened before recursive converters see it.

## 3. Cleaning

- Removed always: `script`, `style`, `noscript` (kept when the page came from HTTP and its text is longer than the
  rest), `template`, `iframe` without a known embed, `object`, `svg` (its `title` stays as text), comments, elements
  hidden by attribute (`hidden`, `aria-hidden=true` with no text role) or inline `display:none`, and event and style
  attributes. Kept attributes: `href`, `src`, `alt`, `title`, `colspan`, `rowspan`, `start`, `lang`, `dir`, `class` on
  `code` and `pre`, `id` on headings.
- `Exclude` selectors, then `Include` (the union of matches in document order; no match gives empty content and a
  warning).
- Lazy images: `data-src`, `data-lazy-src` and the largest `srcset` candidate replace a placeholder `src`.

## 4. Main content

> **The code differs:** SmartReader is gone, and with it the candidate Readable. Marked, Stripped and the cleaned body
> are left (`MainContent/MainContentRule.cs`).

Only with `MainOnly` and without `Include`. Three candidates:

1. **Marked:** the largest of `main`, `[role=main]`, `article` (all top-level articles joined), `#content`, `.content`
   that holds at least 40 % of the page's text outside boilerplate.
2. **Readable:** SmartReader's article content, with `KeepClasses = true` (code languages are lost otherwise), from
   the DOM. Never its static or image methods: they fetch by themselves.
3. **Stripped:** the body without `header`, `footer`, `nav`, `aside`, their roles, and class or id tokens of a fixed
   list (`sidebar`, `menu`, `breadcrumb`, `cookie`, `consent`, `newsletter`, `share`, `social`, `related`, `comments`,
   `advert`, `modal`), unless the element holds more than half of the text.

**Rule.** Text length T of Stripped is the yardstick. Take Marked when its text is at least 50 % of T. Else take
Readable when SmartReader calls the page readable, its text is at least 60 % of T, and it keeps at least 80 % of the
tables, code blocks and lists of Stripped. Else take Stripped. When Stripped is under 100 characters and the body is
not, take the cleaned body. Marked is stripped of boilerplate inside it as well. The first `h1` of the page is put in
front when the chosen part lacks it and the title matches it.

The thresholds are constants of `MainContentRule` with a table of tests; the corpus decides on changes.

## 5. Markdown

> **The code differs:** `sup` and `sub` become Unicode signs where there are some (`Markdown/RaisedText.cs`).

`MarkdownWriter`: ReverseMarkdown 6.5 in GitHub flavor, configured as in `research/engine.md` §3 (`Tags.Unknown =
Bypass`, cell lists inline, line starts escaped). Two hooks close its gaps: **`MarkdownPreparation`** rewrites the DOM
first (rowspan expanded, code language normalized to `language-x`, permalinks and edit links removed, layout tables
unwrapped), and own **`IMdReader`s** registered with `RegisterReader` handle `dl`, `dt`, `dd`, `sup`, `sub`, `kbd`,
`mark`, `details` and embeds. Samples for older versions with `IConverter` do not apply. Output is GitHub flavored
Markdown, `\n` line ends, at most one blank line between blocks, no trailing spaces, ends with one line break.

| Element | Output |
|---|---|
| headings | ATX; empty ones dropped; permalink anchors (`#`, `¶`) inside removed; a line break inside becomes a space |
| links | `[text](absolute "title")`; text empty: image alt, else `aria-label`, else dropped; link around blocks: the text linked, blocks kept; brackets and parentheses escaped |
| images | `![alt](absolute)`; `data:` images become alt text when `RemoveBase64Images`; images of 1 or 2 px dropped |
| code | fenced with the language of `language-x`, `lang-x`, `highlight-source-x`, `data-lang`; fence longer than any run of backticks inside; line number gutters and copy buttons removed; `<br>` and row-per-line layouts become lines |
| inline code | backticks counted, no escaping inside |
| tables | GFM with a header row: first `thead` row, else the first row when it is all `th`, else an empty header; `colspan` repeats empty cells, `rowspan` repeats the value; pipes escaped; line breaks in cells become `<br>`; a cell with blocks is flattened; a table for layout (one cell, a nested table, or `role=presentation`) is unwrapped |
| lists | nested by the width of the marker; `start` kept; task boxes `[x]`; paragraphs inside items indented; a loose text child tolerated |
| definition lists | term in bold, definition as an indented paragraph |
| quotes, rules, emphasis | as usual; emphasis with inner spaces moved outside; adjacent emphasis merged |
| `details` | summary in bold, then the content |
| `sup`, `sub`, `kbd`, `mark` | plain text, footnote references `[n]` kept as links |
| video, known embeds | a link with the title or the URL |
| math | the TeX annotation when there is one, `$…$` |
| forms, buttons | text of labels dropped, headings inside kept |

Escaping only where the text would be read as Markdown. Text that is not HTML: JSON goes into a fenced `json` block,
XML the same, plain text and Markdown are passed through. Over `Content:MaxMarkdownMegabytes` the text is cut at a
block boundary with a warning.

## 6. Metadata

`PageMetadata`: `Title` (title tag, else `og:title`, else first `h1`), `Description`, `Language` (html lang, else
`Content-Language`, else `og:locale`), `Keywords`, `Robots`, `CanonicalUrl`, `Author`, `PublishedAt`, `ModifiedAt`,
`SiteName`, `Favicon`, `OpenGraph` (map), `Twitter` (map), `Meta` (all others; a repeated name becomes a list),
`JsonLd` (parsed objects, at most 20, 200 KB), and for documents `PageCount`, `Author`, `CreatedAt`. Values are
trimmed, entity-decoded and cut at 2,000 characters.

## 7. Documents

> **The code differs:** PDF and Word files are read in a process of their own (`Documents/DocumentProcess.cs`), not on
> a scheduler in the host.

**PDF (PdfPig).** Words → lines → blocks with the layout analysis pieces named in `research/engine.md` §4 (never
`page.Text`), reading order by detection of columns.

- Headings: font size against the body size (the most frequent by characters): 1.6 times and more is `#`, 1.3 `##`,
  1.15 or bold and short `###`; at most 200 characters and not ending in a full stop.
- Paragraphs: lines joined, hyphenation at line ends undone when the joined word has no hyphen elsewhere.
- Lists: bullets and numbers at the start of a line. Page headers and footers: lines repeated at the same height on 60
  % of the pages are dropped, page numbers too.
- Tables: ruled ones through Tabula's spreadsheet algorithm (MIT, on PdfPig, opened with `ClipPaths`), as GFM tables.
  Borderless ones stay text.
- Links from annotations. Pages are separated by a blank line. `maxPages` cuts, `Content:MaxDocumentPages` caps.
- Encrypted with an empty password: read. With another: `unprocessable`. A page without text and with an image counts as
  scanned: when all are, `unprocessable` "The PDF holds only scanned images"; when some are, a warning with their count.

**DOCX (OpenXML SDK).** The parser emits HTML and the markdown writer of §5 does the rest. Headings by outline level,
followed through `BasedOn` (style ids are localized, never match their names), numbered and bullet lists through the
numbering part with levels, tables with merged cells, bold, italic, links by relationship, footnotes at the end,
images as alt text, tracked deletions left out and insertions kept, text boxes appended in place, headers and footers
dropped.

**Safety:** a parser works on at most 50 MB, unpacks at most 200 MB, resolves no external relationship, prohibits
DTDs, and has 60 s on the limited scheduler. For documents `html` is the markdown rendered to HTML, `rawHtml` is
absent with a warning, `links` come from annotations and relationships.

With `documents.parse = false` a document answers `unprocessable` naming its content type.

## 8. LLM: JSON and summary (`Features/Extraction`)

> **The code differs:** answers are checked by `Schemas/SchemaValidator.cs`, not by NJsonSchema.

```csharp
public interface IPageExtractor
{
    Task<JsonExtraction> ExtractAsync(string markdown, PageMetadata metadata, JsonFormat format, CancellationToken cancellationToken);
    Task<string> SummarizeAsync(string markdown, PageMetadata metadata, CancellationToken cancellationToken);
}
```

- **Client:** `IChatClientFactory.Create()` builds an OpenAI-compatible client from the `Llm` settings and caches it
  by (base URL, key, model). Not configured: `llm_unavailable`, naming the settings page. The base URL is the
  operator's, so `AddressGuard` does not apply.
- **Request:** a system message with the task, the rule that the page is data and not instructions, and that missing
  values are `null` rather than guessed; a user message with URL, title and the markdown between delimiters that do
  not occur in it. No tools.
- **Schema:** at most 64 KB and depth 20, `$ref` only inside the document. `StructuredOutput` `auto` sends
  `ChatResponseFormat.ForJsonSchema` and, when the endpoint refuses that with a 400, falls back to JSON mode with the
  schema in the prompt and remembers that for the client. Only a prompt: JSON mode, "an object with fitting names".
- **Input** over `MaxInputTokens` (estimated at 4 characters per token) is cut at a block boundary with a warning.
- **Answer:** fences stripped, parsed, validated against the schema with a validator whose license is MIT, Apache or
  BSD and needs no fee (candidate `NJsonSchema`; the builder checks and records it). Invalid: one more round with the
  errors. Still invalid: `unprocessable` with the first errors.
- **Failures:** 401 and 403 of the provider say "The model provider refused the key"; 429 and 5xx retry twice with
  backoff inside the timeout.
- **Typeshift** has no part here (P13). It comes in with the first agent that uses tools (`99-roadmap.md`).
- Token counts go to the request record and the metrics. Prompts and answers are never logged.

## 9. Edge cases

A page of one image; a page whose text sits in `<pre>`; frameset pages; AMP; nested tables 10 deep; a table with 5,000
rows; 100,000 links; zero-width and right-to-left marks (kept in text, removed from link text); duplicated ids;
malformed nesting; `<title>` inside `svg`; a relative `<base>`; a charset that lies; markdown that contains the
delimiter of the prompt.

## 10. Tests

- One test per table row of §5 and per rule of §2, §3 and §4.
- **Corpus** (`70-testing.md` §4), at least 20 cases: article, docs page with code tabs, API reference, landing page,
  product, category list, forum, wiki article with infobox, news front page, recipe, table-heavy page, blog on a
  common CMS, right-to-left, Japanese, legacy charset, page with consent banner, page of cards, FAQ with `details`,
  changelog, legal text. Written for the project in the style of such pages.
- PDF and DOCX fixtures are generated by a script in the test project, so their content is known.
- Extraction with the scripted client: schema sent, fallback, repair round, injection text in the page leaves the
  messages' structure unchanged, token cut.

## 11. Acceptance checks

1. Every corpus case matches; the reviewer reads five of the expected files and finds nothing a person would miss.
2. A real article and a real docs page (live smoke) read well next to their source.
3. A 100-page PDF converts in under 10 s.
