using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Firecrawl.Scrape;

/// <summary>
/// What the actions of a scrape produced.
/// </summary>
/// <param name="Screenshots">The addresses of the screenshots the actions took.</param>
/// <param name="Scrapes">The pages the actions read.</param>
/// <param name="JavascriptReturns">What the scripts of the actions returned.</param>
/// <param name="Pdfs">The addresses of the PDFs the actions made.</param>
/// <param name="Outcomes">How each action went.</param>
public sealed record CompatActionOutputs(
    IReadOnlyList<string> Screenshots,
    IReadOnlyList<PageScrape> Scrapes,
    IReadOnlyList<ScriptResult> JavascriptReturns,
    IReadOnlyList<string> Pdfs,
    IReadOnlyList<ActionOutcome> Outcomes);
