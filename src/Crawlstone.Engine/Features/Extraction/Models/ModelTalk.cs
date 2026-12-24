using Crawlstone.Engine.Features.Fetching;
using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Features.Extraction.Models;

/// <summary>Everything said about one page: with which settings, to whom, and what it has cost.</summary>
internal sealed class ModelTalk(ModelConnection connection, LlmOptions settings, ModelCalls calls, Deadline deadline)
{
    public ModelConnection Connection { get; } = connection;

    public LlmOptions Settings { get; } = settings;

    public ModelUsage Usage { get; private set; } = ModelUsage.None;

    public List<string> Warnings { get; } = [];

    /// <summary>The model gets no tools, so a page that talks it into something reaches nothing.</summary>
    public async Task<ChatResponse> AskAsync(IReadOnlyList<ChatMessage> messages, ChatResponseFormat format)
    {
        var options = new ChatOptions
        {
            ResponseFormat = format,
            Temperature = (float)Settings.Temperature,
            MaxOutputTokens = Settings.MaxOutputTokens
        };

        var response = await calls.AskAsync(Connection, messages, options, deadline);
        Count(response.Usage);

        return response;
    }

    private void Count(UsageDetails? details)
    {
        var usage = new ModelUsage(details?.InputTokenCount ?? 0, details?.OutputTokenCount ?? 0);
        ExtractionTelemetry.Count(usage);
        Usage = Usage.Plus(usage);
    }
}
