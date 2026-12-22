using System.Text.Json;
using Flint.Features.Extraction;
using Flint.Features.Extraction.Models;
using Flint.Features.Fetching;
using Flint.Tests.Testing.Options;
using Microsoft.Extensions.Logging.Abstractions;

namespace Flint.Tests.Features.Extraction.Support;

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
        new(new Uri("https://shop.test/list?token=fake-secret"), markdown ?? _data.Markdown, new() { Title = _data.Title });

    public Task<JsonExtraction> AskAsync(JsonQuery query, CancellationToken ct) =>
        Extractor.ExtractAsync(Page(), query, Timeouts.Fetch, ct);
}
