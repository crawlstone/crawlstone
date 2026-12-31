using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Jobs;

/// <summary>
/// Says whose jobs an API key can read besides its own.
/// The Engine shares none; a host whose keys belong together may register its own.
/// </summary>
public interface IJobSharing
{
    /// <summary>
    /// The keys whose jobs the caller can read; whether its own is among them makes no difference.
    /// It is asked for callers of the kind <see cref="CallerKind.ApiKey"/> alone. Only the key that started a job can
    /// cancel it or add to it.
    /// </summary>
    Task<IReadOnlyCollection<Guid>> ListKeysAsync(Guid keyId, CancellationToken cancellationToken);
}
