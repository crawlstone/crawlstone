using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Extraction;

/// <summary>
/// Chooses the language model for the pages of a caller.
/// The Engine takes the server's for everyone; a host may register its own, asked for each page.
/// </summary>
public interface IModelSettings
{
    /// <summary>
    /// The settings of the caller's model; ones that name none leave the caller without a model.
    /// <see cref="LlmOptions.ConcurrentPages"/> counts from the server's settings alone.
    /// </summary>
    ValueTask<LlmOptions> GetAsync(Caller caller, CancellationToken cancellationToken);
}
