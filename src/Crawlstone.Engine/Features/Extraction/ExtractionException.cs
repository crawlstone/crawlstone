using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Extraction;

/// <summary>A model that let a page down, and what it cost all the same.</summary>
public sealed class ExtractionException(CrawlstoneError error, ModelUsage usage) : CrawlstoneException(error)
{
    public ModelUsage Usage { get; } = usage;
}
