# Traps: HTML, markdown, documents

## Speed and memory

- Match a caller's selector with `SelectorMatcher`, never `QuerySelectorAll`: AngleSharp takes exponential time on a
  deep DOM.
- AngleSharp walks every script, frame and embed whenever a node leaves the document. Clean the `ReadingCopy`, count
  what you add in `PageBudget`, and look things up once with `Descendants`.
- ReverseMarkdown takes no token. `MarkdownWriter` stops it through its element filter.

## What to leave out

- What a rule leaves out is lost silently, which is worse than a menu too many. Measure prose and headlines of many
  real pages before and after a change.
- `Boilerplate` trusts markup (`nav`, `footer`, a role). A class or id is only a suspicion, since it can name a chapter
  (`#related-objects`): sentences in the box outweigh it.
- A marked part stands for the page only when hardly any prose is left beside it. A front page has headlines and little
  prose, so `MainContentRule` counts both.
- A fence's language comes from the class on `code`.
- `LiteralText` carries characters past ReverseMarkdown as U+FDD0 to U+FDD7. Text added to the DOM afterwards is
  escaped as usual.

## PDF and Office

- PdfPig runs only in `DocumentWorker`, a separate process: 800 bytes can overflow its stack. Nothing there may expect
  the host, its settings or its secrets.
- PdfPig swallows its own errors, running out of memory included, and then calls the page scanned. A limit throws
  `CrawlstoneException` with `TooLarge`, which `DocumentWorker` notes. A filter new in PdfPig needs its size in
  `PdfUnpackedSize`.
- Exit code 134 means a stack overflow or a missing ICU. `DocumentExit` reads stderr to tell.
- The Open XML SDK accepts the main part under any name and content type. `OfficePackage` checks every part.
