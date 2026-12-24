using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Compat.Responses;

public sealed record CompatActionOutputs(
    IReadOnlyList<string> Screenshots,
    IReadOnlyList<PageScrape> Scrapes,
    IReadOnlyList<ScriptResult> JavascriptReturns,
    IReadOnlyList<string> Pdfs);
