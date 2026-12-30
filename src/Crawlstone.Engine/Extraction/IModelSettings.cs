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
    /// The model of the caller, with its owner when it isn't the server's.
    /// <see cref="LlmOptions.ConcurrentPages"/> counts from the server's settings alone.
    /// </summary>
    ValueTask<ModelChoice> GetAsync(Caller caller, CancellationToken cancellationToken);
}
