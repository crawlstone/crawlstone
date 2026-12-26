using Crawlstone.Engine.Extraction.Conversation;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Fetch;
using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Extraction.Models;

// Everything said about one page: with which settings, to whom, and what it has cost
internal sealed class ModelTalk(ModelConnection connection, LlmOptions settings, ModelCalls calls, Deadline deadline)
{
    public ModelConnection Connection { get; } = connection;

    public LlmOptions Settings { get; } = settings;

    public ModelUsage Usage { get; private set; } = ModelUsage.None;

    public List<string> Warnings { get; } = [];

    // The model gets no tools, so a page that talks it into something reaches nothing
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
