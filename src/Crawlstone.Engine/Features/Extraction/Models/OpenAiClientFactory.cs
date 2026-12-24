using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Extensions.AI;
using OpenAI;

namespace Crawlstone.Engine.Features.Extraction.Models;

/// <summary>Clients for whatever speaks OpenAI's chat completions.</summary>
internal sealed class OpenAiClientFactory(IHttpClientFactory clients) : IChatClientFactory
{
    public const string ClientName = "Crawlstone.Llm";

    // The library insists on one; a provider without keys ignores it
    private const string NoKey = "none";

    public IChatClient Create(ModelAddress address)
    {
        var key = new ApiKeyCredential(address.ApiKey is "" ? NoKey : address.ApiKey);
        var options = new OpenAIClientOptions
        {
            Endpoint = address.BaseUrl,

            // `ModelCalls` repeats and `PageExtractor` ends a call, both within the time of the page
            RetryPolicy = new ClientRetryPolicy(maxRetries: 0),
            NetworkTimeout = Timeout.InfiniteTimeSpan,
            Transport = new HttpClientPipelineTransport(clients.CreateClient(ClientName))
        };

        var client = new OpenAIClient(key, options).GetChatClient(address.Model).AsIChatClient();

        return new VerbatimSchemaClient(client);
    }
}
