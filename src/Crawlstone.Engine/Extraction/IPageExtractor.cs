using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Extraction.Results;

namespace Crawlstone.Engine.Extraction;

/// <summary>
/// Has the language model of one caller read a page; <see cref="IPageExtractors"/> has them.
/// Nothing is kept: the same call asks the model again.
/// </summary>
public interface IPageExtractor
{
    /// <summary>
    /// Whether an address and a model are set; without them every call fails as <c>llm_unavailable</c>.
    /// </summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Who brought the model, <c>null</c> for the server's own.
    /// </summary>
    string? Owner { get; }

    /// <summary>
    /// Reads values out of the page.
    /// A failure is a <c>CrawlstoneException</c>: <c>llm_unavailable</c>, <c>timeout</c> or <c>unprocessable</c>.
    /// A failure that cost tokens is an <see cref="ExtractionException"/>.
    /// </summary>
    /// <param name="page">The page to read.</param>
    /// <param name="query">What to read out of it.</param>
    /// <param name="within">The most time the model has, if less than the settings allow.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    Task<JsonExtraction> ExtractAsync(
        PageText page, JsonQuery query, TimeSpan within, CancellationToken cancellationToken);

    /// <summary>
    /// Sums the page up in a few sentences, in its own language.
    /// Fails as <see cref="ExtractAsync"/> does.
    /// </summary>
    /// <param name="page">The page to sum up.</param>
    /// <param name="within">The most time the model has, if less than the settings allow.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    Task<PageSummary> SummarizeAsync(PageText page, TimeSpan within, CancellationToken cancellationToken);

    /// <summary>
    /// Answers a question from the page alone, in the language of the question.
    /// Fails as <see cref="ExtractAsync"/> does.
    /// </summary>
    /// <param name="page">The page to read.</param>
    /// <param name="question">The caller's question.</param>
    /// <param name="within">The most time the model has, if less than the settings allow.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    Task<PageAnswer> AnswerAsync(
        PageText page, string question, TimeSpan within, CancellationToken cancellationToken);

    /// <summary>
    /// Copies the passages of the page that fit a query.
    /// Fails as <see cref="ExtractAsync"/> does.
    /// </summary>
    /// <param name="page">The page to read.</param>
    /// <param name="query">Which passages to copy.</param>
    /// <param name="within">The most time the model has, if less than the settings allow.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    Task<PageAnswer> HighlightAsync(
        PageText page, HighlightQuery query, TimeSpan within, CancellationToken cancellationToken);
}
