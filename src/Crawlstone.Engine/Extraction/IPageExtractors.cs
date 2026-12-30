using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Extraction;

/// <summary>
/// The language models that read pages.
/// </summary>
public interface IPageExtractors
{
    /// <summary>
    /// The model for the pages of a caller, as <see cref="IModelSettings"/> chooses it.
    /// Get it once for each piece of work, or its settings may change in between.
    /// </summary>
    ValueTask<IPageExtractor> GetAsync(Caller caller, CancellationToken cancellationToken);

    /// <summary>
    /// Has the model of these settings read a line of text, to find out whether they work.
    /// </summary>
    Task<ModelTrialResult> TryAsync(LlmOptions settings, CancellationToken cancellationToken);
}
