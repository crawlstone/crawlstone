using Crawlstone.Engine.Features.Extraction;

namespace Crawlstone.Tests.Components.Playground.Support;

// The page only asks whether there is a model
internal sealed class StubExtractor : IPageExtractor
{
    public bool IsConfigured { get; set; } = true;

    public Task<JsonExtraction> ExtractAsync(
        PageText page, JsonQuery query, TimeSpan within, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<PageSummary> SummarizeAsync(PageText page, TimeSpan within, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
