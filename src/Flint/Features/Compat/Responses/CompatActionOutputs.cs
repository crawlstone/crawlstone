using Flint.Features.Scraping;

namespace Flint.Features.Compat.Responses;

public sealed record CompatActionOutputs(
    IReadOnlyList<string> Screenshots,
    IReadOnlyList<PageScrape> Scrapes,
    IReadOnlyList<ScriptResult> JavascriptReturns,
    IReadOnlyList<string> Pdfs);
