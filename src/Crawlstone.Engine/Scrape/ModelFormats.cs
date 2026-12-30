using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Runs;

namespace Crawlstone.Engine.Scrape;

/// <summary>
/// The formats the language model of a caller writes: <c>json</c>, <c>summary</c>, <c>question</c> and
/// <c>highlights</c>.
/// </summary>
public sealed class ModelFormats(IPageExtractor extractor)
{
    /// <summary>
    /// Who brought the model, <c>null</c> for the server's own.
    /// </summary>
    public string? Owner => extractor.Owner;

    /// <summary>
    /// Whether a model will be asked about the page.
    /// </summary>
    public bool AskModel(IReadOnlyList<FormatRequest> formats) => extractor.IsConfigured && formats.Any(IsOfModel);

    /// <summary>
    /// Whether a model writes every format asked for, so that a page without it is worth nothing.
    /// </summary>
    public bool AskOnlyModel(IReadOnlyList<FormatRequest> formats) =>
        extractor.IsConfigured && formats.All(IsOfModel);

    /// <summary>
    /// Fails when a model has to write every format and none is set up, before anybody waits.
    /// </summary>
    public void EnsureServable(IReadOnlyList<FormatRequest> formats)
    {
        if (!extractor.IsConfigured && formats.All(IsOfModel)) throw ModelFailures.NotConfigured();
    }

    // Writes all of them at the same time; <c>Failure</c> is set when the page ends with nothing
    internal async Task<ModelOutputs> WriteAsync(
        IReadOnlyList<FormatRequest> formats, PageText page, TimeSpan within, CancellationToken cancellationToken)
    {
        var writing = formats
            .Where(IsOfModel)
            .Select(format => TryWriteAsync(format, page, within, cancellationToken))
            .ToList();
        var written = await Task.WhenAll(writing);

        return Together(formats, written);
    }

    // What there is of them when no model could be asked, for the same reason
    internal static ModelOutputs Without(IReadOnlyList<FormatRequest> formats, CrawlstoneException reason)
    {
        var missing = formats
            .Where(IsOfModel)
            .Select(format => Missing(format, reason))
            .ToList();

        return Together(formats, missing);
    }

    private static ModelOutputs Together(IReadOnlyList<FormatRequest> formats, IReadOnlyList<ModelOutputs> written)
    {
        var all = written.Aggregate(ModelOutputs.Nothing, (outputs, next) => outputs.Plus(next));
        var hasResult = written.Count < formats.Count || written.Any(output => output.Failure is null);

        return hasResult
            ? all with { Failure = null }
            : all;
    }

    // Everything else of the page is here already, and one format that failed doesn't take it away
    private async Task<ModelOutputs> TryWriteAsync(
        FormatRequest format, PageText page, TimeSpan within, CancellationToken cancellationToken)
    {
        try
        {
            return format switch
            {
                JsonFormat json => await ExtractAsync(json, page, within, cancellationToken),
                QuestionFormat question => await AnswerAsync(question, page, within, cancellationToken),
                HighlightsFormat highlights => await HighlightAsync(highlights, page, within, cancellationToken),
                _ => await SummarizeAsync(page, within, cancellationToken)
            };
        }
        catch (CrawlstoneException exception)
        {
            return Missing(format, exception);
        }
    }

    private static ModelOutputs Missing(FormatRequest format, CrawlstoneException reason)
    {
        // As the result calls it
        var name = format switch
        {
            JsonFormat => "json",
            QuestionFormat => "answer",
            HighlightsFormat => "highlights",
            _ => "summary"
        };

        return new ModelOutputs
        {
            Failure = reason,
            Usage = (reason as ExtractionException)?.Usage ?? ModelUsage.None,
            Warnings = [$"There is no `{name}`: {reason.Error.Message}"],
            TimedOut = reason.Error.Code is ErrorCode.Timeout ? [name] : []
        };
    }

    private async Task<ModelOutputs> ExtractAsync(
        JsonFormat format, PageText page, TimeSpan within, CancellationToken cancellationToken)
    {
        var query = new JsonQuery(format.Schema, format.Prompt);
        var extraction = await extractor.ExtractAsync(page, query, within, cancellationToken);

        return new ModelOutputs
        {
            Json = extraction.Value,
            Usage = extraction.Usage,
            Warnings = extraction.Warnings
        };
    }

    private async Task<ModelOutputs> SummarizeAsync(
        PageText page, TimeSpan within, CancellationToken cancellationToken)
    {
        var summary = await extractor.SummarizeAsync(page, within, cancellationToken);

        return new ModelOutputs
        {
            Summary = summary.Text,
            Usage = summary.Usage,
            Warnings = summary.Warnings
        };
    }

    private async Task<ModelOutputs> AnswerAsync(
        QuestionFormat format, PageText page, TimeSpan within, CancellationToken cancellationToken)
    {
        var answer = await extractor.AnswerAsync(page, format.Question, within, cancellationToken);

        return new ModelOutputs
        {
            Answer = answer.Text,
            Usage = answer.Usage,
            Warnings = answer.Warnings
        };
    }

    private async Task<ModelOutputs> HighlightAsync(
        HighlightsFormat format, PageText page, TimeSpan within, CancellationToken cancellationToken)
    {
        var query = new HighlightQuery(format.Query, format.MaxCharacters);
        var highlights = await extractor.HighlightAsync(page, query, within, cancellationToken);

        return new ModelOutputs
        {
            Highlights = highlights.Text,
            Usage = highlights.Usage,
            Warnings = highlights.Warnings
        };
    }

    internal static bool IsOfModel(FormatRequest format) =>
        format is JsonFormat or SummaryFormat or QuestionFormat or HighlightsFormat;
}
