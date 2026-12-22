using Flint.Features.Extraction;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Scraping;

/// <summary>The formats a language model writes: `json` and `summary`.</summary>
public sealed class ModelFormats(IPageExtractor extractor)
{
    /// <summary>Fails when a model has to write every format and none is set up, before anybody waits.</summary>
    public void EnsureServable(IReadOnlyList<FormatRequest> formats)
    {
        if (!extractor.IsConfigured && formats.All(IsOfModel)) throw ModelFailures.NotConfigured();
    }

    /// <summary>Has all of them written at the same time. `Failure` is set when the page ends with nothing.</summary>
    internal async Task<ModelOutputs> WriteAsync(
        IReadOnlyList<FormatRequest> formats, PageText page, TimeSpan within, CancellationToken cancellationToken)
    {
        var writing = formats
            .Where(IsOfModel)
            .Select(format => TryWriteAsync(format, page, within, cancellationToken))
            .ToList();
        if (writing.Count == 0) return ModelOutputs.Nothing;

        var written = await Task.WhenAll(writing);
        var hasResult = writing.Count < formats.Count || written.Any(output => output.Failure is null);
        var all = written.Aggregate((outputs, next) => outputs.Plus(next));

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
            return format is JsonFormat json
                ? await ExtractAsync(json, page, within, cancellationToken)
                : await SummarizeAsync(page, within, cancellationToken);
        }
        catch (FlintException exception)
        {
            var name = format is JsonFormat ? "json" : "summary";

            return new ModelOutputs
            {
                Failure = exception,
                Usage = (exception as ExtractionException)?.Usage ?? ModelUsage.None,
                Warnings = [$"There is no `{name}`: {exception.Error.Message}"]
            };
        }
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

    private static bool IsOfModel(FormatRequest format) => format is JsonFormat or SummaryFormat;
}
