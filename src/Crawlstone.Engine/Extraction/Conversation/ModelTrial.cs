using System.Globalization;
using System.Text.Json;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Extraction.Conversation;

// Has the model read a line of text into JSON: address, key, model and structured output in one
internal sealed partial class ModelTrial(
    IPageExtractor extractor, IOptionsMonitor<LlmOptions> options, NetworkClock clock, ILogger<ModelTrial> logger)
    : ISettingsTest
{
    // Somebody waits at the button
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    private static readonly PageText Page = new(
        new Uri("https://example.com/"), "Test", "The apple is green.");

    private static readonly JsonQuery Query = new(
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

    public string Section => LlmOptions.Section;

    public string Name => "model";

    public bool IsReady => extractor.IsConfigured;

    public async Task<SettingsTestResult> RunAsync(CancellationToken cancellationToken)
    {
        var model = options.CurrentValue.Model.Trim();
        var start = clock.Now;

        try
        {
            await extractor.ExtractAsync(Page, Query, Limit, cancellationToken);
            var seconds = clock.Since(start).TotalSeconds.ToString("0.0", CultureInfo.CurrentCulture);

            return new SettingsTestResult(true, $"{model} answered in {seconds} s.");
        }
        catch (CrawlstoneException failure)
        {
            return new SettingsTestResult(false, SentenceOf(failure.Error));
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogUnexpected(exception.GetType().Name);
            return new SettingsTestResult(
                false, "The model could not be tried. The log of the server tells more.");
        }
    }

    // What didn't fit is about a page and a schema nobody here has seen
    private static string SentenceOf(CrawlstoneError error) =>
        ModelFailures.IsUnfitting(error)
            ? "The model answered, but not in the form it was asked for. Try another structured output or model."
            : error.Message;

    // The type alone: a message can quote the key or the answer
    [LoggerMessage(Level = LogLevel.Warning, Message = "The test of the language model failed with {Exception}")]
    private partial void LogUnexpected(string exception);
}
