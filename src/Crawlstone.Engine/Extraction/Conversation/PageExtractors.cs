using System.Globalization;
using System.Text.Json;
using Crawlstone.Engine.Extraction.Models;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Extraction.Conversation;

internal sealed partial class PageExtractors(
    IModelSettings choice, ModelConnections connections, ModelCalls calls, NetworkClock clock,
    ILogger<PageExtractors> logger)
    : IPageExtractors
{
    // Somebody waits at the button
    private static readonly TimeSpan TrialLimit = TimeSpan.FromSeconds(30);

    private static readonly PageText TrialPage = new(
        new Uri("https://example.com/"), "Test", "The apple is green.");

    private static readonly JsonQuery TrialQuery = new(
        Schema: JsonElement.Parse(
            """
            {
              "type": "object",
              "properties": { "color": { "type": "string" } },
              "required": ["color"],
              "additionalProperties": false
            }
            """),
        Prompt: "The color of the apple.");

    public async ValueTask<IPageExtractor> GetAsync(Caller caller, CancellationToken cancellationToken) =>
        Of(await choice.GetAsync(caller, cancellationToken));

    // Into JSON: address, key, model and structured output in one
    public async Task<ModelTrialResult> TryAsync(LlmOptions settings, CancellationToken cancellationToken)
    {
        var start = clock.Now;

        try
        {
            await Of(new ModelChoice(settings)).ExtractAsync(TrialPage, TrialQuery, TrialLimit, cancellationToken);
            var seconds = clock.Since(start).TotalSeconds.ToString("0.0", CultureInfo.CurrentCulture);

            return new ModelTrialResult(true, $"{settings.Model.Trim()} answered in {seconds} s.");
        }
        catch (CrawlstoneException failure)
        {
            return new ModelTrialResult(false, SentenceOf(failure.Error));
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogUnexpected(exception.GetType().Name);
            return new ModelTrialResult(
                false, "The model could not be tried. The log of the server tells more.");
        }
    }

    private PageExtractor Of(ModelChoice model) => new(connections, calls, model, clock);

    // What didn't fit is about a page and a schema nobody here has seen
    private static string SentenceOf(CrawlstoneError error) =>
        ModelFailures.IsUnfitting(error)
            ? "The model answered, but not in the form it was asked for. Try another structured output or model."
            : error.Message;

    // The type alone: a message can quote the key or the answer
    [LoggerMessage(Level = LogLevel.Warning, Message = "The test of the language model failed with {Exception}")]
    private partial void LogUnexpected(string exception);
}
