using System.Text.Json;
using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>What a language model wrote about a page; whatever it couldn't is a warning.</summary>
internal sealed record ModelOutputs
{
    public static ModelOutputs Nothing { get; } = new();

    public JsonElement? Json { get; init; }

    public string? Summary { get; init; }

    public ModelUsage Usage { get; init; } = ModelUsage.None;

    public IReadOnlyList<string> Warnings { get; init; } = [];

    public CrawlstoneException? Failure { get; init; }

    public ModelOutputs Plus(ModelOutputs other) =>
        new()
        {
            Json = Json ?? other.Json,
            Summary = Summary ?? other.Summary,
            Usage = Usage.Plus(other.Usage),
            Warnings = [.. Warnings.Union(other.Warnings)],
            Failure = Failure ?? other.Failure
        };
}
