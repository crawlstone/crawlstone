using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Tests.Components.Playground.Support;

// One for everyone
internal sealed class StubExtractors(IPageExtractor extractor) : IPageExtractors
{
    public ValueTask<IPageExtractor> GetAsync(Caller caller, CancellationToken cancellationToken) =>
        ValueTask.FromResult(extractor);

    public Task<ModelTrialResult> TryAsync(LlmOptions settings, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
