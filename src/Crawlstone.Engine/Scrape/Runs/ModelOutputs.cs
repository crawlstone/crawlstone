using System.Text.Json;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Scrape.Runs;

// What a language model wrote about a page; whatever it couldn't is a warning
internal sealed record ModelOutputs
{
    public static ModelOutputs Nothing { get; } = new();

    public JsonElement? Json { get; init; }

    public string? Summary { get; init; }

    public string? Answer { get; init; }

    public string? Highlights { get; init; }

    public ModelUsage Usage { get; init; } = ModelUsage.None;

    public IReadOnlyList<string> Warnings { get; init; } = [];

    // Names of the formats no time was left for
    public IReadOnlyList<string> TimedOut { get; init; } = [];

    public CrawlstoneException? Failure { get; init; }

    public ModelOutputs Plus(ModelOutputs other) =>
        new()
        {
            Json = Json ?? other.Json,
            Summary = Summary ?? other.Summary,
            Answer = Answer ?? other.Answer,
            Highlights = Highlights ?? other.Highlights,
            Usage = Usage.Plus(other.Usage),
            Warnings = [.. Warnings.Union(other.Warnings)],
            TimedOut = [.. TimedOut, .. other.TimedOut],
            Failure = Failure ?? other.Failure
        };
}
