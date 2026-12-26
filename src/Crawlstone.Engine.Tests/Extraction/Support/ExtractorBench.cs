using System.Text.Json;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Extraction.Conversation;
using Crawlstone.Engine.Extraction.Models;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Tests.Testing.Options;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Engine.Tests.Extraction.Support;

// The extractor with a scripted model, on settings a test may change
internal sealed class ExtractorBench
{
    private readonly ExtractionTestData _data;

    public ExtractorBench(ExtractionTestData data, TimeProvider? time = null)
    {
        _data = data;
        Settings = new LlmOptions
        {
            BaseUrl = "http://model.test/v1",
            ApiKey = data.Key,
            Model = data.Model
        };

        var clock = new NetworkClock(time ?? Clock);
        var calls = new ModelCalls(clock, NullLogger<ModelCalls>.Instance);
        Extractor = new PageExtractor(
            new ModelConnections(Model, Clock), calls, new FixedOptions<LlmOptions>(Settings), clock);
    }

    public ScriptedChatClient Model { get; } = new();

    public EagerClock Clock { get; } = new();

    public LlmOptions Settings { get; }

    public IPageExtractor Extractor { get; }

    public static JsonElement Schema(string json) => JsonDocument.Parse(json).RootElement.Clone();

    public PageText Page(string? markdown = null) =>
        new(new Uri("https://shop.test/list?token=fake-secret"), _data.Title, markdown ?? _data.Markdown);

    public Task<JsonExtraction> AskAsync(JsonQuery query, CancellationToken ct) =>
        Extractor.ExtractAsync(Page(), query, Timeouts.Fetch, ct);
}
