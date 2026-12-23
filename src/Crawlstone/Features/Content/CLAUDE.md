# Traps: content: HTML, markdown, documents

- AngleSharp matches a selector with combinators in exponential time on a deep DOM. A caller's selector goes through
  `SelectorMatcher`, never `QuerySelectorAll`.
- ReverseMarkdown takes no token: `MarkdownWriter` stops it through its element filter. It reads a wrapper's class: a
  fence's language is on `code`.
- What `Boilerplate` or `HiddenElements` takes for a frame is gone without a word, and that is worse than a menu too
  many. A class or an id names chapters as well (`#related-objects`, `a.header`): try a new word on many real pages
  first.
- `Boilerplate` is certain of markup alone (`nav`, `footer`, a role). A name is a suspicion: sentences in the box (`Prose`)
  outweigh it. A marked part (`MarkedContent`) stands for the page only when hardly any prose is left beside it.
- What a rule leaves out is lost without a word, so measure it: the prose and the headlines of real pages before and
  after. A front page is headlines and has hardly any prose; `MainContentRule` counts both.
- `LiteralText` sends signs past ReverseMarkdown as noncharacters (U+FDD0 to U+FDD7). Text put into the DOM after it is
  escaped as usual; a formula stands in `span.crawlstone-formula`.
- AngleSharp goes through every script, frame, embed and base of a document whenever a node leaves it, copies open
  formatting elements into each block, and ReverseMarkdown pads each row to the widest. Clean the `ReadingCopy`, count
  what you add in `PageBudget`, and look things up once with `Descendants`.
- PdfPig runs only in `DocumentWorker`, a process `DocumentProcess` starts through `StartupHook`: a PDF of 800 bytes
  overflows its stack, and `PdfDocument.Open` takes no token. Nothing in that process may expect the host, its settings
  or its secrets. Only the parser tests, on documents they made, call `PdfParser` in their own process.
- PdfPig swallows what a font or a table of its own fails with, memory included, and takes the page for a scanned one.
  A limit in a parser throws `CrawlstoneException` with `TooLarge`: `DocumentWorker` notes it, and every
  `OutOfMemoryException`, where it is thrown. A filter of a new PdfPig needs its size in `PdfUnpackedSize`.
- .NET ends with code 134 for a stack overflow in PdfPig and for a missing ICU alike. `DocumentExit` reads the first
  words of stderr, and only what a document can do is "damaged".
- The Open XML SDK reads the main part under any name, in pieces, and with any content type. `WordParser` checks every
  part, never by its name.
