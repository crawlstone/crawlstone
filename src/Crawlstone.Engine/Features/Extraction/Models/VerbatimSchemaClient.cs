using System.Text.Json;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using AIChatMessage = Microsoft.Extensions.AI.ChatMessage;

namespace Crawlstone.Engine.Features.Extraction.Models;

// Sends a schema as written: the library makes every property required, drops limits and fails on a list in `items`
internal sealed class VerbatimSchemaClient(IChatClient inner) : DelegatingChatClient(inner)
{
    public override Task<ChatResponse> GetResponseAsync(
        IEnumerable<AIChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (options?.ResponseFormat is not ChatResponseFormatJson { Schema: { } schema, SchemaName: var name })
            return base.GetResponseAsync(messages, options, cancellationToken);

        var verbatim = options.Clone();
        verbatim.RawRepresentationFactory = _ => OptionsWith(schema, name);

        return base.GetResponseAsync(messages, verbatim, cancellationToken);
    }

    // The library fills in only what is not set here
    private static ChatCompletionOptions OptionsWith(JsonElement schema, string? name) =>
        new()
        {
            ResponseFormat = OpenAI.Chat.ChatResponseFormat.CreateJsonSchemaFormat(
                name ?? "answer", BinaryData.FromString(schema.GetRawText()))
        };
}
