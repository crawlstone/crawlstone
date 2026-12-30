using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Extraction.Results;

/// <summary>
/// A failed answer of a model, with what it cost all the same.
/// </summary>
public sealed class ExtractionException(CrawlstoneError error, ModelUsage usage, bool hasAsked)
    : CrawlstoneException(error)
{
    /// <summary>
    /// Tokens spent before the failure.
    /// </summary>
    public ModelUsage Usage { get; } = usage;

    /// <summary>
    /// Whether the model was asked at all. The provider then has the page, whatever it told about tokens.
    /// </summary>
    public bool HasAsked { get; } = hasAsked;
}
