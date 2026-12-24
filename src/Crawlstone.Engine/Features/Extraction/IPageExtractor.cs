namespace Crawlstone.Engine.Features.Extraction;

/// <summary>What a language model makes of a page. Nothing is kept: the same call asks the model again.</summary>
public interface IPageExtractor
{
    /// <summary>Whether an address and a model are set; without them every call fails as `llm_unavailable`.</summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Reads values out of the page. `within` caps the time of the settings. A failure is a CrawlstoneException:
    /// `llm_unavailable`, `timeout`, or `unprocessable` when no answer fits the schema. One that cost tokens is an
    /// `ExtractionException`.
    /// </summary>
    Task<JsonExtraction> ExtractAsync(
        PageText page, JsonQuery query, TimeSpan within, CancellationToken cancellationToken);

    /// <summary>Sums the page up in a few sentences, in its own language. Fails as `ExtractAsync` does.</summary>
    Task<PageSummary> SummarizeAsync(PageText page, TimeSpan within, CancellationToken cancellationToken);
}
