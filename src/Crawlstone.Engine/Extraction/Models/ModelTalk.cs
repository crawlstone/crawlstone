using Crawlstone.Engine.Extraction.Conversation;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Fetch;
using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Extraction.Models;

// Everything said about one page: with which settings, to whom, and what it has cost
internal sealed class ModelTalk(ModelConnection connection, LlmOptions settings, ModelCalls calls, Deadline deadline)
{
    // What the settings say, until the provider refuses it
    private float? _temperature = (float)settings.Temperature;

    public ModelConnection Connection { get; } = connection;

    public LlmOptions Settings { get; } = settings;

    public ModelUsage Usage { get; private set; } = ModelUsage.None;

    /// <summary>
    /// Whether the page went out, even if nothing came back.
    /// </summary>
    public bool HasAsked { get; private set; }

    public List<string> Warnings { get; } = [];

    // Opens the talk with the temperature of the settings, or without one when the model refuses that
    public async Task<TOpening> OpenAsync<TOpening>(Func<Task<TOpening>> open)
    {
        var record = Connection.RecordOf((float)Settings.Temperature);
        if (record.IsRefused) return await OpenWithoutTemperatureAsync(open);

        try
        {
            var opening = await open();
            record.Taken();

            return opening;
        }
        catch (ModelRefusalException) when (!record.IsTaken)
        {
            // Only an answer to the same question without it shows that the temperature was to blame
            var opening = await OpenWithoutTemperatureAsync(open);
            record.Refused();

            return opening;
        }
    }

    // The model gets no tools, so a page that talks it into something reaches nothing
    public async Task<ChatResponse> AskAsync(IReadOnlyList<ChatMessage> messages, ChatResponseFormat? format)
    {
        var options = new ChatOptions
        {
            ResponseFormat = format,
            Temperature = _temperature,
            MaxOutputTokens = Settings.MaxOutputTokens
        };

        HasAsked = true;
        var response = await calls.AskAsync(Connection, messages, options, deadline);
        Count(response.Usage);

        return response;
    }

    private Task<TOpening> OpenWithoutTemperatureAsync<TOpening>(Func<Task<TOpening>> open)
    {
        _temperature = null;

        return open();
    }

    private void Count(UsageDetails? details)
    {
        var usage = new ModelUsage(details?.InputTokenCount ?? 0, details?.OutputTokenCount ?? 0);
        ExtractionTelemetry.Count(usage);
        Usage = Usage.Plus(usage);
    }
}
