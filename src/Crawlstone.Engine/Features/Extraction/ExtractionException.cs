using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Extraction;

/// <summary>
/// A failed answer of a model, with what it cost all the same.
/// </summary>
public sealed class ExtractionException(CrawlstoneError error, ModelUsage usage) : CrawlstoneException(error)
{
    /// <summary>
    /// Tokens spent before the failure.
    /// </summary>
    public ModelUsage Usage { get; } = usage;
}
